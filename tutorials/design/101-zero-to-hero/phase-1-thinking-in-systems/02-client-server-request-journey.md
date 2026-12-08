---
track: design
level: 101
phase: 1
phase_name: thinking-in-systems
lesson: 02
title: "Client, server and the request journey"
time: 35 min
prerequisites: [design-101-01]
versions: { format: "Markdown and conservative Mermaid syntax; renderer-dependent" }
verified: 2026-12-06 on Windows 11 (run by the maintainer)
source: source/design/101-zero-to-hero/phase-1-thinking-in-systems/02-client-server-request-journey/
assets: []
---

# 02. Client, server and the request journey


## What you will be able to do
By the end of this lesson you will be able to:
- Identify the client, server, request and response in a web visit.
- Read message order in a sequence diagram.
- Predict what the diagram does not promise about timing or failures.

## Recap
1. What should you name before drawing?
   <details><summary>Answer</summary>The reader, one question and the scope.</details>

2. What does an arrow label add?
   <details><summary>Answer</summary>It explains the meaning of the relationship, not merely that two boxes are connected.</details>

## Why it matters
At a restaurant, a guest asks a waiter for a menu and the waiter brings one back. The two directions are different jobs. A web visit has the same request-and-reply shape, even when both programs happen to run on one computer.

## What you will build
A sequence diagram of one successful catalogue-page request. The scope begins with a visitor opening the page and ends when the browser displays it; it does not model every internet step.

## Before you start
- Complete lesson 01. Use the same text editor and browser; no server or website installation is required.
- Time: 35 minutes including reading, saving the files and the exercise.
- Source pack (optional): every file is shown in full. The finished files, the exercise starter and the solution are in https://github.com/Uee03/Code101 under `source/design/101-zero-to-hero/phase-1-thinking-in-systems/02-client-server-request-journey/`. Download and extract as in [lesson 01](01-what-architecture-is.md#before-you-start); open the extracted folder, not the ZIP.
- Nothing is run: no command, server or database.

## Steps
### Step 1. Prepare a separate work folder
Same procedure as [lesson 01, Step 1](01-what-architecture-is.md#step-1-prepare-a-separate-work-folder); only the folder name changes.
1. Open your home folder, then `code101/design101` (created in lesson 01).
2. Create a folder named `lesson02` there. Windows: **right-click an empty area > New > Folder**. macOS: **File > New Folder**. Linux: the file manager's **New Folder** action.
3. Open your plain-text editor. Save each file below with **File > Save As** into `code101/design101/lesson02`, typing the exact filename. Windows Notepad: set **Save as type** to **All files** and **Encoding** to **UTF-8**. macOS: decline appending `.txt`. VS Code: **Ctrl+S** (macOS **Command+S**).

Expected result: `code101/design101/lesson02` exists and holds only this lesson's files as you add them.

### Step 2. Learn the words
A **client** is a program that asks another program for something. A **server** is a program that answers requests. A **request** is the message asking for work; a **response** is its reply. A **sequence diagram** lists participants across the top and messages in order down the page. A **participant** is one person or program in that interaction.

**HTTP**, Hypertext Transfer Protocol, is a set of web request and response rules. `GET` asks to retrieve a resource, such as the page at `/catalogue`. `200 OK` is an HTTP success status. **HTTPS** protects HTTP in transit with encryption; it does not by itself decide who may read a record.

### Step 3. Write one web-request journey
In `code101/design101/lesson02`, create `request.mmd`. The visitor is a human actor. Browser and Server are programs. Read the arrows from top to bottom, not left to right.

**File: `lesson02/request.mmd`**
```text
sequenceDiagram
  actor Visitor
  participant Browser
  participant Server
  Visitor->>Browser: Open catalogue
  Browser->>Server: GET /catalogue
  Server-->>Browser: 200 OK and page
  Browser-->>Visitor: Show catalogue
```

`sequenceDiagram` selects the notation. `actor` gives the human a distinct symbol; `participant` declares the two programs in display order. `->>` marks a request or action here. `-->>` marks a reply here. The colon separates each arrow from its message. These are our conventions; dashed lines do not inherently mean failure.

Check: `lesson02/request.mmd` contains exactly the listing above.

### Step 4. Save the readable companion
In `code101/design101/lesson02`, create `diagram-sources.md` with the content below, copying only what is inside the outer four-backtick wrapper (including the inner three-backtick lines), as in [lesson 01, Step 4](01-what-architecture-is.md#step-4-save-the-readable-companion). Keep it in step with `request.mmd` if you edit that file.

<details><summary>Complete companion document</summary>

**File: `lesson02/diagram-sources.md`**
````markdown
# Diagram source listings

These listings reproduce the editable diagram sources in this folder.

## request.mmd

```mermaid
sequenceDiagram
  actor Visitor
  participant Browser
  participant Server
  Visitor->>Browser: Open catalogue
  Browser->>Server: GET /catalogue
  Server-->>Browser: 200 OK and page
  Browser-->>Visitor: Show catalogue
```
````

</details>

### Step 5. Predict, then inspect
Predict which message must come immediately before Show catalogue. Is a response the same as the screen being drawn?

## Run it
Preview `request.mmd` exactly as in [lesson 01, Run it](01-what-architecture-is.md#run-it): open the file, select all and copy; open https://mermaid.live/; click the **Code** panel, select all, paste the raw file text without backticks; read the preview on the right. Use only invented examples in a hosted tool.

**Expected output (typical):** Visitor, Browser and Server appear across the top. Four messages descend in order: Open catalogue; GET /catalogue; 200 OK and page; Show catalogue.

## How it works
The visitor asks the browser to open the catalogue. The browser requests the page. The server replies with the page; then the browser displays it. The browser is the client in this interaction. A server may itself become a client when asking another service for help.

Vertical position gives message order, not elapsed seconds. The diagram does not promise instant replies. It shows a **happy path**, one successful scenario. A **scenario** is one concrete interaction under stated conditions.

**Misconception:** every arrow is a separate machine. **Correction:** arrows join participants; participants are roles or programs and need not be separate computers. We intentionally omit address lookup, connection setup, extra image requests and failure replies. Lesson 05 uses a longer sequence for Tasks and Teams.

## Try it
### 1. Guided practice
Replace the TODO messages with a visit to an opening-hours page. Use `/hours` as its path. Keep the same three participants and four messages. The last message should describe what the visitor sees.

1. In your file manager open `code101/design101` and create the folder `lesson02-try`.
2. Save the starter below as `lesson02-try/request.mmd` (same saving procedure as Step 1). A `TODO` is a placeholder to replace, not Mermaid syntax. With the source pack you can instead copy its `exercise/starter` folder beside `lesson02` and rename the **copy** to `lesson02-try`.
3. Replace the four TODO texts, save, and preview the file as in Run it.

<details><summary>Complete starter files</summary>

**File: `lesson02-try/request.mmd` (starter)**
```text
sequenceDiagram
  actor Visitor
  participant Browser
  participant Server
  Visitor->>Browser: TODO action
  Browser->>Server: TODO request
  Server-->>Browser: TODO response
  Browser-->>Visitor: TODO display
```

</details>

Save every changed file and preview it as in Run it, using the exercise file, not the original. Do not open the solution before trying.

### 2. Change practice
Change the example to a page that is unavailable. Use the plain response label Page unavailable rather than guessing an error number, and make the last message consistent.

### 3. Stretch (optional)
Explain where a slow reply might keep the visitor waiting. Do not invent a time measurement.

<details><summary>Solution to guided practice</summary>

**File: `lesson02-try/request.mmd` (solution)**
```text
sequenceDiagram
  actor Visitor
  participant Browser
  participant Server
  Visitor->>Browser: Open opening hours
  Browser->>Server: GET /hours
  Server-->>Browser: 200 OK and hours page
  Browser-->>Visitor: Show opening hours
```

Compare your saved file with this one: same participants and four messages. Your change and stretch answers may differ.

</details>

## Check yourself
1. Which program is the client when Browser asks Server for the page?
   <details><summary>Answer</summary>Browser. Client and server describe roles in an interaction, not permanent kinds of computer.</details>

2. Predict what happens in the picture if Show catalogue is moved above the response.
   <details><summary>Answer</summary>The picture would claim the browser shows the received page before receiving it. The order would contradict this scenario.</details>

3. Does the gap between messages measure network delay?
   <details><summary>Answer</summary>No. This simple diagram shows order only, and the happy path does not describe failure handling.</details>

## Common mistakes
These are likely symptoms to inspect, not captured error messages.

| Symptom | Cause | Fix |
|---|---|---|
| The human appears to send HTTP directly | Browser was omitted | Keep the visitor action separate from the browser request. |
| The page is displayed before the reply | Message lines are out of order | Put receiving the page before showing it. |
| A dashed reply is read as a failed reply | Line appearance was mistaken for a status code | Read its message; the example uses dashed lines for replies. |

## Best practice
Declare participants first and show one named scenario rather than every possible journey. Source: Mermaid, [Sequence diagrams](https://mermaid.js.org/syntax/sequenceDiagram.html).

## Going further
[Lesson 05](../phase-2-diagram-toolkit/05-mermaid-in-depth.md) adds an already-signed-in request with an explicit access check.

## Summary
- You practised how to identify the client, server, request and response in a web visit.
- You practised how to read message order in a sequence diagram.
- You practised how to predict what the diagram does not promise about timing or failures.

## Next lesson
[03. Layers and responsibilities](03-layers-and-responsibilities.md): assign jobs to parts instead of mixing every concern.

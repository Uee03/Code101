---
track: design
level: 101
phase: 2
phase_name: diagram-toolkit
lesson: 07
title: "draw.io: editable diagrams"
time: 60 min
prerequisites: [design-101-06]
versions: { format: "uncompressed draw.io XML", editor: "VS Code with the Draw.io Integration extension (hediet.vscode-drawio), or the draw.io Desktop app, or app.diagrams.net in a browser" }
verified: 2026-12-06 on Windows 11 (run by the maintainer)
source: source/design/101-zero-to-hero/phase-2-diagram-toolkit/07-drawio-editable-diagrams/
assets: []
---

# 07. draw.io: editable diagrams


## What you will be able to do
By the end of this lesson you will be able to:
- Save an editable draw.io diagram as uncompressed XML.
- Install a draw.io editor (VS Code extension, desktop app or browser) and open the file in it.
- Edit a label, move a shape, add a shape and a connector, and save uncompressed XML.
- Explain how identifiers, geometry and references keep shapes connected.

## Recap
1. What does the C4 container view add to context?
   <details><summary>Answer</summary>The applications and data stores inside the named system boundary, with responsibilities and relationships.</details>

2. Is Keycloak's physical location what sets our boundary?
   <details><summary>Answer</summary>No. We chose the work-planning responsibility boundary and stated identity as external to it.</details>

## Why it matters
A city planner may start with a written route description, then move buildings around on a reusable drawing. Saving only a screenshot loses that freedom. draw.io gives us a canvas while keeping an editable diagram source.

## What you will build
A three-shape Tasks and Teams request-path sketch in a `.drawio` file, edited by hand in a draw.io editor you install in this lesson. This small view intentionally omits sign-in, users and access-check detail; it is not the complete C4 model from lesson 06.

## Before you start
- Prerequisite: lesson 06. Time: 60 minutes including reading, saving the files, installing an editor and the exercise.
- Folder to work in: `code101/design101/lesson07` inside your home folder. Step 1 creates it.
- What to install: **one** of the three draw.io routes below (Step 6 gives every click for each). Pick one and use only its labelled steps. Route A needs VS Code (installed in [lesson 05, Option A](05-mermaid-in-depth.md#preview-choices-local-editor-or-github) if you followed it). Do not install anything on a managed device without approval.

| Route | Tool | Version | Why | Check it works | Download |
|---|---|---|---|---|---|
| A (recommended) | VS Code plus the extension **Draw.io Integration**, id `hediet.vscode-drawio`, publisher Henning Dieterichs (unofficial; it bundles an offline draw.io) | any current VS Code and extension | edit `.drawio` files next to your lesson files, no browser needed | `code --list-extensions` prints a list that contains `hediet.vscode-drawio` | https://code.visualstudio.com/download and https://marketplace.visualstudio.com/items?itemName=hediet.vscode-drawio |
| B | draw.io Desktop (the official standalone app from JGraph) | any current release | works offline without VS Code | the app starts and shows a draw.io window with the menus File, Edit, View, Arrange, Extras, Help | https://github.com/jgraph/drawio-desktop/releases |
| C (no install) | the web editor app.diagrams.net in a browser | none | quickest start, nothing to install | https://app.diagrams.net/ opens a canvas with a shape panel on the left | https://app.diagrams.net/ |

- Source pack (optional): every file is shown in full. The finished files, the exercise starter and the solution are in https://github.com/Uee03/Code101 under `source/design/101-zero-to-hero/phase-2-diagram-toolkit/07-drawio-editable-diagrams/`. Download and extract as in [lesson 01](../phase-1-thinking-in-systems/01-what-architecture-is.md#before-you-start); open the extracted folder, not the ZIP.
- Nothing is run: no command, server or database.

## Steps
### Step 1. Prepare a separate work folder
Same procedure as [lesson 01, Step 1](../phase-1-thinking-in-systems/01-what-architecture-is.md#step-1-prepare-a-separate-work-folder); only the folder name changes.
1. Open your home folder, then `code101/design101` (created in lesson 01).
2. Create a folder named `lesson07` there. Windows: **right-click an empty area > New > Folder**. macOS: **File > New Folder**. Linux: the file manager's **New Folder** action.
3. Open your plain-text editor. Save each file below with **File > Save As** into `code101/design101/lesson07`, typing the exact filename. Windows Notepad: set **Save as type** to **All files** and **Encoding** to **UTF-8**, so `system.drawio` does not become `system.drawio.txt`. macOS: decline appending `.txt`. VS Code: **Ctrl+S** (macOS **Command+S**).
4. Windows: keep **File Explorer > View > Show > File name extensions** switched on (Windows 10: **View > File name extensions**) so you can read the real names.

Expected result: `code101/design101/lesson07` exists and will hold `system.drawio` and `diagram-sources.md`, and later `system-edited.drawio`.

### Step 2. Learn the words
**draw.io**, also called **diagrams.net**, is a diagram editor. A `.drawio` file can hold **XML**, Extensible Markup Language: structured text with named elements and attributes. An **element** is a named part between angle brackets; an **attribute** is a named value such as `id="web"`. A **vertex** means a shape in the drawing; its **geometry** gives position and size. You can copy this complete file without becoming an XML programmer. The diagram remains editable; a screenshot alone would not preserve these shapes and connectors.

### Step 3. Save the complete editable diagram
In `code101/design101/lesson07`, create `system.drawio`. Save this as plain text with the exact extension `.drawio`, not `.xml.txt`. It is deliberately uncompressed XML: readable text rather than an opaque encoded diagram. No XML comments or external image assets are used.

**File: `lesson07/system.drawio`**
```xml
<mxfile host="app.diagrams.net">
  <diagram id="tasks" name="Tasks and Teams">
    <mxGraphModel dx="1000" dy="600" grid="1" gridSize="10" guides="1" tooltips="1" connect="1" arrows="1" fold="1" page="1" pageScale="1" pageWidth="1100" pageHeight="700" math="0" shadow="0">
      <root>
        <mxCell id="0"/>
        <mxCell id="1" parent="0"/>
        <mxCell id="web" value="Web client" style="rounded=1;whiteSpace=wrap;html=1;fillColor=#dae8fc;strokeColor=#6c8ebf;" vertex="1" parent="1">
          <mxGeometry x="40" y="40" width="140" height="60" as="geometry"/>
        </mxCell>
        <mxCell id="api" value="Backend API" style="rounded=1;whiteSpace=wrap;html=1;fillColor=#dae8fc;strokeColor=#6c8ebf;" vertex="1" parent="1">
          <mxGeometry x="220" y="40" width="140" height="60" as="geometry"/>
        </mxCell>
        <mxCell id="db" value="PostgreSQL" style="shape=cylinder3;whiteSpace=wrap;html=1;fillColor=#d5e8d4;strokeColor=#82b366;" vertex="1" parent="1">
          <mxGeometry x="400" y="40" width="100" height="70" as="geometry"/>
        </mxCell>
        <mxCell id="call" value="Read tasks" style="edgeStyle=orthogonalEdgeStyle;rounded=1;html=1;endArrow=block;endFill=1;" edge="1" source="web" target="api" parent="1">
          <mxGeometry relative="1" as="geometry"/>
        </mxCell>
        <mxCell id="query" value="Read records" style="edgeStyle=orthogonalEdgeStyle;rounded=1;html=1;endArrow=block;endFill=1;" edge="1" source="api" target="db" parent="1">
          <mxGeometry relative="1" as="geometry"/>
        </mxCell>
      </root>
    </mxGraphModel>
  </diagram>
</mxfile>
```

The expected canvas has Web client, Backend API and PostgreSQL in a horizontal row. The connectors say Read tasks and Read records. Colours are optional cues; text labels carry all meaning.

Check: `lesson07/system.drawio` contains exactly the listing above.

### Step 4. Save the readable companion
In `code101/design101/lesson07`, create `diagram-sources.md` with the content below, copying only what is inside the outer four-backtick wrapper (including the inner three-backtick lines), as in [lesson 01, Step 4](../phase-1-thinking-in-systems/01-what-architecture-is.md#step-4-save-the-readable-companion). Keep it in step with `system.drawio` if you edit that file.

<details><summary>Complete companion document</summary>

**File: `lesson07/diagram-sources.md`**
````markdown
# Diagram source listings

These listings reproduce the editable diagram sources in this folder.

## system.drawio

```xml
<mxfile host="app.diagrams.net">
  <diagram id="tasks" name="Tasks and Teams">
    <mxGraphModel dx="1000" dy="600" grid="1" gridSize="10" guides="1" tooltips="1" connect="1" arrows="1" fold="1" page="1" pageScale="1" pageWidth="1100" pageHeight="700" math="0" shadow="0">
      <root>
        <mxCell id="0"/>
        <mxCell id="1" parent="0"/>
        <mxCell id="web" value="Web client" style="rounded=1;whiteSpace=wrap;html=1;fillColor=#dae8fc;strokeColor=#6c8ebf;" vertex="1" parent="1">
          <mxGeometry x="40" y="40" width="140" height="60" as="geometry"/>
        </mxCell>
        <mxCell id="api" value="Backend API" style="rounded=1;whiteSpace=wrap;html=1;fillColor=#dae8fc;strokeColor=#6c8ebf;" vertex="1" parent="1">
          <mxGeometry x="220" y="40" width="140" height="60" as="geometry"/>
        </mxCell>
        <mxCell id="db" value="PostgreSQL" style="shape=cylinder3;whiteSpace=wrap;html=1;fillColor=#d5e8d4;strokeColor=#82b366;" vertex="1" parent="1">
          <mxGeometry x="400" y="40" width="100" height="70" as="geometry"/>
        </mxCell>
        <mxCell id="call" value="Read tasks" style="edgeStyle=orthogonalEdgeStyle;rounded=1;html=1;endArrow=block;endFill=1;" edge="1" source="web" target="api" parent="1">
          <mxGeometry relative="1" as="geometry"/>
        </mxCell>
        <mxCell id="query" value="Read records" style="edgeStyle=orthogonalEdgeStyle;rounded=1;html=1;endArrow=block;endFill=1;" edge="1" source="api" target="db" parent="1">
          <mxGeometry relative="1" as="geometry"/>
        </mxCell>
      </root>
    </mxGraphModel>
  </diagram>
</mxfile>
```
````

</details>

### Step 5. Predict, then inspect
Before opening the file, predict: how many vertices and edges are there? If api is renamed as an identifier but the edges still target api, will those references still identify a shape?

### Step 6. Install a draw.io editor (one route)
**Terms:** the **canvas** is the drawing area in the middle of the editor; a **shape** is a box or other figure on it; a **connector** is a line or arrow joined to two shapes; the **Format panel** is the side panel that shows options for the selected shape. Do only your route.

**Route A: VS Code and the Draw.io Integration extension (recommended)**
1. Make sure VS Code is installed. Open a **new** terminal (Windows PowerShell, macOS Terminal or your Linux terminal) and run `code --version`. Expected: three lines (a version number such as `1.xx.x`, a commit id, an architecture). If the command is not found, install VS Code with steps 1 to 2 of [lesson 05, Option A](05-mermaid-in-depth.md#preview-choices-local-editor-or-github).
2. Start VS Code. Click the **Extensions** icon on the left edge (a square made of four squares), or press **Ctrl+Shift+X** (macOS **Command+Shift+X**). The **Extensions** view opens with a search box at its top.
3. Click the search box, type `hediet.vscode-drawio` and press Enter. One result appears: **Draw.io Integration**, publisher **Henning Dieterichs**. Click it, then click **Install**. Expected: the **Install** button is replaced by other buttons such as **Disable** and **Uninstall**.
4. Terminal alternative to steps 2 and 3: run `code --install-extension hediet.vscode-drawio`. Typical message: `Extension 'hediet.vscode-drawio' ... was successfully installed.`
5. Check: run `code --list-extensions`. Expected: a list that contains the line `hediet.vscode-drawio`.

**Route B: draw.io Desktop**
1. Windows (PowerShell): run `winget install --id JGraph.Draw -e`, then start **draw.io** from the Start menu. If `winget` is not found, open https://github.com/jgraph/drawio-desktop/releases/latest, download `draw.io-<version>-windows-installer.exe` (installs for all users and asks for administrator approval) or `draw.io-<version>.msi` (installs for your user only, no administrator rights), double-click it and accept the defaults.
2. macOS (Terminal): run `brew install --cask drawio`, or download `draw.io-universal-<version>.dmg` from the same releases page, open it and drag **draw.io** into **Applications**. If macOS asks you to confirm opening an app downloaded from the internet, choose **Open**. Start **draw.io** from **Applications**.
3. Linux (Debian, Ubuntu): download `drawio-amd64-<version>.deb` from the releases page, then in the folder that holds it run `sudo apt install ./drawio-amd64-<version>.deb`. Start **draw.io** from the applications menu. Without `apt`, download the `.AppImage`, run `chmod +x drawio-x86_64-<version>.AppImage`, then start it with `./drawio-x86_64-<version>.AppImage`.
4. Check: the app opens a window with the menus **File**, **Edit**, **View**, **Arrange**, **Extras**, **Help**. If it first shows a dialog offering to create a new diagram or open an existing one, close the dialog or choose **Cancel**; Step 7 opens the file from the **File** menu. Menu layouts differ slightly between the Classic and Fusion interfaces; every command named below exists in both.

**Route C: the web editor, nothing to install**
1. In a browser open https://app.diagrams.net/. Expected: a canvas with a shape panel on the left and the menus **File**, **Edit**, **View**, **Arrange**, **Extras**, **Help** above it.
2. If it asks where to save diagrams, choose **Device**. Do not connect a cloud account for this exercise. Use only these invented labels in a hosted editor; use an offline route (A or B) for private architecture.

### Step 7. Open a working copy of the diagram
1. In your file manager open `code101/design101/lesson07` and make a copy of `system.drawio` named `system-edited.drawio` in the same folder. Windows: right-click `system.drawio` and choose **Copy**, right-click an empty area and choose **Paste**, then select the new file, press **F2**, type `system-edited.drawio` and press Enter. macOS: select the file, choose **File > Duplicate**, then press Return on the new file, type `system-edited.drawio` and press Return. Linux: right-click > **Copy**, right-click an empty area > **Paste**, then right-click the new file > **Rename** and type the name. Keep `system.drawio` unchanged.
2. Open `system-edited.drawio`:
   - **Route A:** in VS Code choose **File > Open Folder...**, select `code101/design101/lesson07` and click **Select Folder** (if a trust prompt appears, choose **Yes, I trust the authors**: this is your own folder). In the **Explorer** list on the left click `system-edited.drawio`. If the file opens as XML text, click the **...** (More Actions) button at the top right of the editor, or right-click the tab, choose **Reopen Editor With...** and pick the entry whose name contains **draw.io**. To read the XML later, pick **Text Editor** from the same list.
   - **Route B:** in draw.io Desktop choose **File > Open...**, select `system-edited.drawio` and click **Open**. On Windows you can instead right-click the file, choose **Open with** and pick **draw.io**.
   - **Route C:** in app.diagrams.net choose **File > Open From > Device**, select `system-edited.drawio` and click **Open**. If asked, choose **Open in This Window**.
3. Expected: a canvas with a blue rounded box **Web client**, a blue rounded box **Backend API** and a green cylinder **PostgreSQL** in one row, joined by an arrow labelled **Read tasks** and an arrow labelled **Read records**. If you see XML text (Route A) or nothing (Routes B and C), repeat step 2.

### Step 8. Change a label
1. Click the **Backend API** box once. Expected: small square handles appear around it and the **Format** panel opens on the right.
2. Double-click the words **Backend API**. Expected: a text cursor appears inside the box.
3. Press **Ctrl+A** (macOS **Command+A**) to select the old text and type `API: enforce team access`.
4. Click an empty part of the canvas to finish editing. Expected: the box now reads **API: enforce team access**. This changes documentation, not the real API.

### Step 9. Move a shape and watch its connectors follow
1. Click and hold the **API: enforce team access** box, drag it about 100 pixels downwards into empty canvas and release the mouse button.
2. Expected: the box moves and both arrows stay attached to it, still labelled **Read tasks** and **Read records**. The connectors follow because each stores the ids of its `source` and `target` shapes (see How it works).
3. Press **Ctrl+Z** (macOS **Command+Z**) once. Expected: the box jumps back into the row.

### Step 10. Add a shape and a connector
1. Hover the pointer over the **API: enforce team access** box until four small blue arrows appear around it.
2. Click the blue arrow that points **down**. If a selection box of shapes pops up, click the first shape in it. Expected: draw.io places a new shape below the API box, joined to it by a new connector.
3. Double-click the new shape's text, press **Ctrl+A** (macOS **Command+A**), type `Keycloak` and click an empty part of the canvas.
4. Double-click the middle of the new connector line, type `Check token` and click an empty part of the canvas. Expected: a shape **Keycloak** below the API box with an arrow labelled **Check token**.
5. Other ways to add a shape (both from the draw.io manual): double-click empty canvas and pick a shape from the box that appears, or click a shape in the **General** library in the left panel.

### Step 11. Save, check the file is readable text, and reopen
1. Save: press **Ctrl+S** (macOS **Command+S**). Route A and B save into `system-edited.drawio` in place. Route C in Edge or Chrome also saves in place; in Firefox or Safari the browser downloads `system-edited.drawio` into your Downloads folder, so move that file into `lesson07` and replace the old copy.
2. If your editor offers **File > Properties**, open it and make sure **Compressed** is not ticked, then confirm and save again. Uncompressed XML keeps the file readable and lets Git show a changed label.
3. Open `system-edited.drawio` in your plain-text editor (Route A: **Reopen Editor With...** > **Text Editor**). Expected: readable lines such as `<mxCell id="api" value="API: enforce team access" ...`. If instead the `<diagram>` element holds one long block of unreadable letters, the file is compressed: untick **Compressed** as in step 2 and save again.
4. Close the diagram (Route A: close the tab; Route B: close the window; Route C: close the browser tab), then open `system-edited.drawio` again as in Step 7. Expected: your new label and the **Keycloak** shape are still there and each shape can be selected on its own. You have kept an editable source, not just a picture.

## Run it
There is no application command. Steps 6 to 11 are the run: install one editor, open the copy, change a label, move a shape, add a shape and a connector, save, reopen.

**Expected output (typical):** Three shapes and two labelled connectors, plus the shape and connector you added. Moving a shape keeps its attached connectors connected. After a save by an editor the XML may be written differently (ids, order, attribute spelling) but is equivalent. Do not confuse the XML text view with the drawing canvas.

## How it works
Read the XML from outside in. `mxfile` is the file wrapper; its `host` names the editor. `diagram` names one page with a unique id. `mxGraphModel` holds canvas settings. `root` contains all cells. Cells `0` and `1` establish the root and default layer.

Each shape is an `mxCell` with `vertex="1"`. Its `id` is the reference name, `value` the visible label, `style` the semicolon-separated appearance settings, and `parent="1"` its layer. Its `mxGeometry` supplies x/y position and width/height; `as="geometry"` identifies that child's role. Shapes use columns 40, 220 and 400 on a grid rather than overlapping.

Each connector has `edge="1"`, `source` and `target` referencing existing ids, and a geometry child with `relative="1"`. `edgeStyle=orthogonalEdgeStyle` routes right-angle lines. `endArrow=block` and `endFill=1` make filled arrowheads at targets; `rounded=1` softens corners. `whiteSpace=wrap` wraps shape text, `html=1` enables label formatting, and `fillColor`/`strokeColor` set fill/outline colours. `shape=cylinder3` distinguishes the database shape without relying on colour. No waypoints or hand-attached endpoints are needed.

The model settings `dx`/`dy` retain editor view information; `grid`/`gridSize` set the visible grid; `guides`, `tooltips`, `connect`, `arrows` and `fold` enable editing aids. `page`, `pageScale`, `pageWidth` and `pageHeight` configure the page. `math="0"` and `shadow="0"` disable optional equation rendering and shadows. Page size does not describe a server's capacity.

All ids are unique, every reference exists, and every shape/edge has geometry. In XML attribute text, a literal ampersand must be written `&amp;` and a less-than sign as `&lt;`. This file has no such label characters.

**PNG** is a common image-file format. **Misconception:** a PNG export is the editable source. **Correction:** an ordinary PNG screenshot contains pixels, not these separate shapes and references. Keep the `.drawio` original even if you later export an image.

## Try it
### 1. Guided practice
Replace the starter's TODO label with a short API responsibility: enforce team access. Change only the visible label, not its id or connector references. The canvas should still have three shapes and two connectors.

1. In your file manager open `code101/design101` and create the folder `lesson07-try`.
2. Save the starter below as `lesson07-try/system.drawio` (same saving procedure as Step 1). A `TODO` is a placeholder to replace, not draw.io syntax. With the source pack you can instead copy its `exercise/starter` folder beside `lesson07` and rename the **copy** to `lesson07-try`.
3. Open `lesson07-try/system.drawio` in your draw.io route (Step 7, item 2), double-click the box that reads **TODO responsibility**, select all its text, type `API: enforce team access`, click empty canvas and save with **Ctrl+S** (macOS **Command+S**). Do not paste XML into Mermaid Live Editor.

<details><summary>Complete starter files</summary>

**File: `lesson07-try/system.drawio` (starter)**
```xml
<mxfile host="app.diagrams.net">
  <diagram id="tasks" name="Tasks and Teams">
    <mxGraphModel dx="1000" dy="600" grid="1" gridSize="10" guides="1" tooltips="1" connect="1" arrows="1" fold="1" page="1" pageScale="1" pageWidth="1100" pageHeight="700" math="0" shadow="0">
      <root>
        <mxCell id="0"/>
        <mxCell id="1" parent="0"/>
        <mxCell id="web" value="Web client" style="rounded=1;whiteSpace=wrap;html=1;fillColor=#dae8fc;strokeColor=#6c8ebf;" vertex="1" parent="1">
          <mxGeometry x="40" y="40" width="140" height="60" as="geometry"/>
        </mxCell>
        <mxCell id="api" value="TODO responsibility" style="rounded=1;whiteSpace=wrap;html=1;fillColor=#dae8fc;strokeColor=#6c8ebf;" vertex="1" parent="1">
          <mxGeometry x="220" y="40" width="140" height="60" as="geometry"/>
        </mxCell>
        <mxCell id="db" value="PostgreSQL" style="shape=cylinder3;whiteSpace=wrap;html=1;fillColor=#d5e8d4;strokeColor=#82b366;" vertex="1" parent="1">
          <mxGeometry x="400" y="40" width="100" height="70" as="geometry"/>
        </mxCell>
        <mxCell id="call" value="Read tasks" style="edgeStyle=orthogonalEdgeStyle;rounded=1;html=1;endArrow=block;endFill=1;" edge="1" source="web" target="api" parent="1">
          <mxGeometry relative="1" as="geometry"/>
        </mxCell>
        <mxCell id="query" value="Read records" style="edgeStyle=orthogonalEdgeStyle;rounded=1;html=1;endArrow=block;endFill=1;" edge="1" source="api" target="db" parent="1">
          <mxGeometry relative="1" as="geometry"/>
        </mxCell>
      </root>
    </mxGraphModel>
  </diagram>
</mxfile>
```

</details>

Do not open the solution before trying. Check: the file still has three shapes and two connectors, and the middle box reads **API: enforce team access**.

### 2. Change practice
In `lesson07-try/system.drawio` drag the **PostgreSQL** cylinder about 100 pixels downwards, save with **Ctrl+S** (macOS **Command+S**), close the diagram and open it again. Confirm that the **Read records** arrow is still attached to the cylinder. A different position is not a different system design.

### 3. Stretch (optional)
Explain which omitted identity relationship would matter if this were a complete access-security review. Do not add unknown platform services.

<details><summary>Solution to guided practice</summary>

**File: `lesson07-try/system.drawio` (solution)**
```xml
<mxfile host="app.diagrams.net">
  <diagram id="tasks" name="Tasks and Teams">
    <mxGraphModel dx="1000" dy="600" grid="1" gridSize="10" guides="1" tooltips="1" connect="1" arrows="1" fold="1" page="1" pageScale="1" pageWidth="1100" pageHeight="700" math="0" shadow="0">
      <root>
        <mxCell id="0"/>
        <mxCell id="1" parent="0"/>
        <mxCell id="web" value="Web client" style="rounded=1;whiteSpace=wrap;html=1;fillColor=#dae8fc;strokeColor=#6c8ebf;" vertex="1" parent="1">
          <mxGeometry x="40" y="40" width="140" height="60" as="geometry"/>
        </mxCell>
        <mxCell id="api" value="API: enforce team access" style="rounded=1;whiteSpace=wrap;html=1;fillColor=#dae8fc;strokeColor=#6c8ebf;" vertex="1" parent="1">
          <mxGeometry x="220" y="40" width="140" height="60" as="geometry"/>
        </mxCell>
        <mxCell id="db" value="PostgreSQL" style="shape=cylinder3;whiteSpace=wrap;html=1;fillColor=#d5e8d4;strokeColor=#82b366;" vertex="1" parent="1">
          <mxGeometry x="400" y="40" width="100" height="70" as="geometry"/>
        </mxCell>
        <mxCell id="call" value="Read tasks" style="edgeStyle=orthogonalEdgeStyle;rounded=1;html=1;endArrow=block;endFill=1;" edge="1" source="web" target="api" parent="1">
          <mxGeometry relative="1" as="geometry"/>
        </mxCell>
        <mxCell id="query" value="Read records" style="edgeStyle=orthogonalEdgeStyle;rounded=1;html=1;endArrow=block;endFill=1;" edge="1" source="api" target="db" parent="1">
          <mxGeometry relative="1" as="geometry"/>
        </mxCell>
      </root>
    </mxGraphModel>
  </diagram>
</mxfile>
```

Compare your saved file with this one: the middle box now has the new label; ids, shapes and connectors are unchanged. Your change and stretch answers may differ (a tool save may rewrite positions or attribute order).

</details>

## Check yourself
1. What makes the supplied .drawio source different from a screenshot?
   <details><summary>Answer</summary>It retains structured cells, geometry and connections in editable XML.</details>

2. Predict the reference problem if id="api" becomes id="backend" but edges still refer to api.
   <details><summary>Answer</summary>The edges would reference an id that no longer exists. Rename only the visible value unless you update every reference too.</details>

3. Which of the three routes needs no install?
   <details><summary>Answer</summary>Route C, the web editor at app.diagrams.net. Route A needs VS Code plus the `hediet.vscode-drawio` extension; Route B needs the draw.io Desktop app.</details>

## Common mistakes
These are likely symptoms to inspect, not captured error messages.

| Symptom | Cause | Fix |
|---|---|---|
| Raw XML is shown instead of shapes | The file opened in a text editor | Route A: **Reopen Editor With...** and pick the draw.io entry. Routes B and C: open it through the app's **File > Open**. |
| `code --list-extensions` does not list `hediet.vscode-drawio` | The extension is not installed, or an older terminal was used | Install it (Step 6, Route A), then run the command in a new terminal. |
| The Route C download lands in Downloads, not in `lesson07` | Firefox and Safari download instead of saving in place | Move the downloaded file into `lesson07` and replace the old copy. |
| The `<diagram>` element holds one long block of unreadable letters | The file was saved compressed | **File > Properties**, untick **Compressed**, save again. |
| A shape or connector disappears after a hand edit | An id/reference or geometry was removed | Compare against the complete original and restore the missing structure. |
| An image cannot be edited shape by shape | An ordinary screenshot/export was opened | Reopen the .drawio original, not the screenshot. |

## Best practice
Preserve the editable .drawio source, not only an exported picture. Source: the draw.io integration publisher, [Draw.io Integration](https://marketplace.visualstudio.com/items?itemName=hediet.vscode-drawio).

## Going further
Phase 2 mixed review: choose sequence for message order, class for concepts, ER for stored keys, state for one task's lifecycle, and a C4 context view for neighbours. Explain why the three shapes here are neither three logical layers nor a complete system context. Lesson 17 records why design choices were made.

## Summary
- You practised how to save an editable draw.io diagram as uncompressed XML.
- You practised how to open and edit the file in diagrams.net or VS Code.
- You practised how to explain how identifiers, geometry and references keep shapes connected.

## Next lesson
[08. Why design matters](../phase-3-solid/08-why-design-matters.md): the code half of this level starts here, with coupling, cohesion and code smells. [17. Architecture decision records](../phase-5-documenting-decisions/17-architecture-decision-records.md) returns to documenting choices after the code lessons; you may jump ahead to it.

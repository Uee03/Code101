---
track: web
level: 101
phase: 1
phase_name: html-and-css
lesson: 01
title: "How the web works + your first HTML page"
time: 60 min
prerequisites: [none]
versions: { browser: "current Edge/Chrome/Firefox", node: "26.13.1", npm: "11.20.0" }
verified: 2026-11-23 on Windows 11; smoke checks only
source: source/web/101-zero-to-hero/phase-1-html-and-css/01-first-html-page/
assets: []
---

# 01. How the web works + your first HTML page

## Why it matters
A restaurant menu describes what you can order; a waiter carries requests and brings back dishes. The web is similar: a browser asks a server for a page, then displays what it receives. Today your own computer supplies the file; you need an editor, a browser and, for later lessons, Node.js.

## What you will build
Your first page: a browser tab called My first page, a large Hello, web! heading and one sentence underneath. Before that, a complete toolbox for the whole level: an editor, a browser and Node.js, installed and checked.

## Before you start
- Time: 60 min, about half of it downloading and installing.
- No previous programming knowledge is required. You need a computer you may install programs on (on a work or school PC you may need IT approval) and an internet connection for the downloads.
- Folder: you create `code101\lesson01` in Step 5. Every later lesson uses its own folder `code101\lessonNN`.
- Source (optional): every file is shown in full in this lesson, so you can follow without it. The finished code, the exercise starter and the solution are in the
  course repository https://github.com/Uee03/Code101 under `source/web/101-zero-to-hero/phase-1-html-and-css/01-first-html-page/` (on that page choose **Code, Download ZIP**, or run
  `git clone https://github.com/Uee03/Code101.git`). Always type your own work in your own folder and use the source only to compare.

### What to install
| Tool | Version | Why you need it | Check it works | Official download |
|---|---|---|---|---|
| **VS Code** | any current release | The editor in which you write every file | **Help > About** shows a version number (macOS: **Code > About Visual Studio Code**) | [code.visualstudio.com/download](https://code.visualstudio.com/download) |
| **A browser** | a current Edge, Chrome or Firefox | Shows your pages; its developer tools are used from lesson 05 | Type `edge://version` (Edge), `chrome://version` (Chrome) or `about:support` (Firefox) in the address bar: a version number appears | Edge is preinstalled on Windows; [Chrome](https://www.google.com/chrome/); [Firefox](https://www.mozilla.org/firefox/new/) |
| **Node.js with npm** | Node **26.13.1**, npm **11.20.0** | Runs JavaScript outside the browser (lesson 08) and runs the TypeScript compiler (lessons 10 to 12) | `node --version` prints `v26.13.1`; `npm --version` prints `11.20.0` | [nodejs.org/en/download/archive/v26.13.1](https://nodejs.org/en/download/archive/v26.13.1) |

TypeScript 7.0.2 is not installed now: lesson 10 installs it inside each project, never globally. Live Server (a VS Code extension) is installed in lesson 03 when you first need it.

## Steps

### Step 1. Install VS Code
**VS Code** is an editor: an app for writing plain-text files such as HTML. Pick the line for your system.

1. **Windows, installer:** open [code.visualstudio.com/download](https://code.visualstudio.com/download). To pick the right file, open Settings > System > About and read **System type**: choose the **x64 User Installer** for an x64 PC or the **Arm64** one for an ARM PC. Open the downloaded file, accept the license, keep the default folder, click Next through the options, then Install and Finish. **Windows, command instead:** in PowerShell (Start menu > type PowerShell > Enter) run `winget install --id Microsoft.VisualStudioCode -e` and answer **Y** if it asks to accept the source agreements.
2. **macOS:** download the .dmg from the same page, open it and drag **Visual Studio Code.app** into **Applications**, then open it from Applications. (With Homebrew you may instead run `brew install --cask visual-studio-code` in Terminal.)
3. **Ubuntu/Debian Linux:** download the .deb from the same page, open it in the graphical software center, choose **Install**, then start **Visual Studio Code** from the applications menu. For another distribution follow the [official Linux setup](https://code.visualstudio.com/docs/setup/linux).
4. Open VS Code. Close the **Welcome** tab with the x on its tab.

Expected result: an empty VS Code window. Check: **Help > About** (macOS: **Code > About Visual Studio Code**) shows a version number. Official setup pages: [Windows](https://code.visualstudio.com/docs/setup/windows), [macOS](https://code.visualstudio.com/docs/setup/mac).

### Step 2. Install or check a browser
A **browser** shows web pages. You need one current Edge, Chrome or Firefox.

1. **Windows 10 and 11:** Microsoft Edge is already installed (Start menu > **Microsoft Edge**). To use another browser, download [Chrome](https://www.google.com/chrome/) or [Firefox](https://www.mozilla.org/firefox/new/), open the installer and follow its prompts. Command alternatives in PowerShell: `winget install --id Google.Chrome -e` or `winget install --id Mozilla.Firefox -e`.
2. **macOS:** Edge is not preinstalled. Download [Chrome](https://www.google.com/chrome/) or [Firefox](https://www.mozilla.org/firefox/new/), open the .dmg and drag the app into **Applications**. (Homebrew: `brew install --cask google-chrome` or `brew install --cask firefox`.)
3. **Ubuntu Linux:** Firefox is preinstalled (applications menu > **Firefox**). Otherwise download Firefox from the link above or Chrome's .deb and open it in the software center.
4. Open the browser. In its address bar type `edge://version`, `chrome://version` or `about:support` (the one that matches your browser) and press Enter.

Expected result: a page that lists a version number. If the page says the browser is out of date, use its update button before continuing.

### Step 3. Install Node.js (it includes npm)
**Node.js** runs JavaScript outside the browser; **npm** is the package manager that comes with it (it downloads reusable code in lesson 10). You need them from lesson 08. The lessons pin **Node 26.13.1** and **npm 11.20.0** (an **LTS**, Long-Term Support, release line), so every command prints the same numbers as this text. Do not choose v27 (Alpha).

1. Open the [Node 26.13.1 download archive](https://nodejs.org/en/download/archive/v26.13.1). Its [release table](https://nodejs.org/en/about/previous-releases) marks v26 as LTS.
2. **Windows:** Settings > System > About lists **System type**. Download **node-v26.13.1-x64.msi** (choose the ARM64 .msi only on an ARM PC) from the archive. Open it, click Next, accept the license, keep the default folder and the **npm** and **Add to PATH** features, then Next > Install > Finish. Optional native-addon build tools are not needed. Approve the administrator prompt. **Windows, command instead:** in PowerShell run `winget install --id OpenJS.NodeJS.LTS --version 26.13.1 -e`.
3. **macOS:** download **node-v26.13.1.pkg** from the archive, open it, then Continue, accept the license, Install and Close. Enter your Mac password when asked.
4. **Linux (Ubuntu/Debian x64):** download **node-v26.13.1-linux-x64.tar.xz** in your browser. In **Files > Downloads** right-click it > **Extract Here**, then move the extracted folder **node-v26.13.1-linux-x64** into your Home folder. On an ARM64 PC use **node-v26.13.1-linux-arm64.tar.xz** and write arm64 instead of x64 everywhere below. For another distribution use the [official download selector](https://nodejs.org/en/download): choose **Linux** and your architecture and follow the commands it shows, and do not run both routes.

Expected result: the installer finishes without an error (Linux: the folder sits in Home). The check is in the next step.

### Step 4. Check Node and npm in a terminal
A **terminal** is a window in which you type commands to your computer. VS Code has one built in.

1. If VS Code was open during the install, close it completely and open it again: a terminal started earlier does not see the new program. The reason is **PATH**, the list of folders the computer searches for commands.
2. Choose **Terminal > New Terminal**. A panel opens at the bottom of VS Code. On Windows it is **PowerShell** (if a menu asks for a shell, choose PowerShell). The text before the `>` (on macOS and Linux before the `$` or `%`) is the **prompt**: it is not part of a command, so never type it.
3. **Linux archive route only:** type this once in every new terminal (it adds Node to PATH for that terminal only; ARM64 users write arm64):

**Folder: any (Linux)**
```bash
export PATH="$HOME/node-v26.13.1-linux-x64/bin:$PATH"
```
Expected result: no output.

4. Type each command and press Enter:

**Folder: any (Windows PowerShell, macOS and Linux: identical commands)**
```powershell
node --version
npm --version
```

Expected output:
```text
v26.13.1
11.20.0
```

If **node** is not found, finish Step 3, close VS Code completely and reopen it (Linux: repeat the export line). If Windows PowerShell instead prints that **npm.ps1 cannot be loaded because running scripts is disabled on this system** (typical message, with your own install folder):
```text
npm : File <node-install>\npm.ps1 cannot be loaded because running scripts is disabled on this system. For
more information, see about_Execution_Policies at https:/go.microsoft.com/fwlink/?LinkID=135170.
```
type **npm.cmd --version** instead (it prints 11.20.0) and write **npm.cmd** and **npx.cmd** wherever a later lesson says npm or npx. You do not need to change the execution policy; on a managed PC ask IT rather than weakening it. macOS and Linux keep npm and npx.

5. Close the terminal panel with the **x** at its top right. Lessons 01 to 07 need no terminal.

### Step 5. Make and open your own folder
A **folder** groups files; a **file** stores saved text. Windows only, once: in File Explorer choose **View > Show > File name extensions** (Windows 10: View > File name extensions) so a file is never secretly named index.html.txt.

1. Open your user folder: **Windows**, press Win+E, click the address bar, type `%USERPROFILE%` and press Enter; **macOS**, Finder > Go > Home; **Linux**, your file manager > Home.
2. If a folder named **code101** exists there, open it. Otherwise create it: **Windows** right-click an empty area > New > Folder; **macOS** File > New Folder; **Linux** the New Folder button. Name it **code101** and open it.
3. Inside code101 create a new folder the same way and name it **lesson01**.
4. In VS Code choose **File > Open Folder**, select code101/lesson01, then **Select Folder** (macOS: **Open**). If asked **Do you trust the authors of the files in this folder?**, choose **Yes, I trust the authors**: it is your own folder.

Expected result: the left **Explorer** panel (the file list) shows **lesson01** as its top folder.

How to create each file in this course: hover beside the top folder name in the Explorer and click **New File** (the small page icon with a plus), type the exact file name shown and press Enter. Copy the complete listing from the lesson (not the backticks around it), click inside the new empty file, paste, then press **Ctrl+S** (macOS **Command+S**). A dot on an editor tab means unsaved: save until it disappears.

### Step 6. Write index.html
Create `index.html` directly in lesson01 as described in Step 5. Paste the full file and save. `title` names the tab; `body` supplies the page content.

**File: `index.html`**
```html
<!doctype html>
<html lang="en">
<head>
  <meta charset="utf-8">
  <meta name="viewport" content="width=device-width, initial-scale=1">
  <title>My first page</title>
</head>
<body>
  <h1>Hello, web!</h1>
  <p>I am learning to build websites.</p>
</body>
</html>
```

Expected result: the file appears at the exact path in the explorer; no unsaved dot remains.

### Step 7. Open your saved page
1. In your file manager open code101/lesson01.
2. Right-click index.html > **Open with** and choose Edge, Chrome or Firefox (macOS: **Open With**). Double-click works if HTML is already linked to a browser. VS Code's text view is not the page preview.
3. Look at the browser's address bar: it starts with **file:///**, which means this is a file on your computer, not a page downloaded from the internet.

Expected result: your heading and sentence appear. If you see the HTML source text instead, see Common mistakes. After every later edit, save in VS Code, then reload the browser tab with **Ctrl+R** (macOS **Command+R**). The automatic reload of Live Server is installed in lesson 03 and is not needed here.

## Run it
Steps 6 and 7 are the run. To repeat: save all files, open code101/lesson01/index.html in the browser as in Step 7 and reload.

**Expected browser result:** The tab reads My first page. On a plain white page, Hello, web! appears as a large bold heading; underneath is I am learning to build websites. There are no buttons or pictures.

## How it works
A **browser** (Edge, Chrome or Firefox) reads web files and displays them. A **server** is a program that answers requests for files; your browser is the **client**, the program making the request. **HTTP** (Hypertext Transfer Protocol) is the set of rules for those requests and responses. A **URL** (Uniform Resource Locator) is an address: an https:// address asks a server, while file:/// opens a local file. **HTTPS** is HTTP protected by encryption during transport.

**HTML** (Hypertext Markup Language) describes a page's structure. A **tag** is a marker in angle brackets: `<p>` begins a paragraph and `</p>` ends it. An **element** is the opening tag, contents and closing tag together. **Nesting** means placing an element inside another; close the inside element first.

`<!doctype html>` asks the browser to use modern HTML rules. `<html>` wraps the document; `lang="en"` tells reading tools the language is English. An **attribute** is extra information inside an opening tag, such as lang. `<head>` contains information about the page, not the main visible content. `charset="utf-8"` allows international text. The **viewport** is the part of the browser window where the page shows. The viewport line makes the page use the device's available width; lesson 07 explains responsive layout. `<title>` names the browser tab. `<body>` contains visible content. `<h1>` is the main heading, and `<p>` is a paragraph. CSS controls appearance in lesson 04; JavaScript adds behavior in lesson 08.

## Try it
Make the page greet Ada and describe her as a web beginner. The heading should read Hello, Ada! and the paragraph I am a web beginner. Keep the tab title unchanged.

**Separate exercise folder:** in your file manager, open code101, select your completed **lesson01** folder, copy and paste it beside the original, then rename the copy **lesson01-try**. In VS Code choose **File > Open Folder** and open that copy. If using the optional repository instead, copy the **starter** folder from this lesson's exercise folder and rename the copy **lesson01-try**; do not put starter inside another folder. The starter is identical to your finished lesson files.

Editable starter files follow in full. 

<details><summary>Starter files</summary>

**File: `index.html` (starter)**
```html
<!doctype html>
<html lang="en">
<head>
  <meta charset="utf-8">
  <meta name="viewport" content="width=device-width, initial-scale=1">
  <title>My first page</title>
</head>
<body>
  <h1>Hello, web!</h1>
  <p>I am learning to build websites.</p>
</body>
</html>
```

</details>

For the browser exercise, open lesson01-try/index.html in the file manager. Save and reload after edits.

<details><summary>Solution</summary>

**File: `index.html`**
```html
<!doctype html>
<html lang="en">
<head>
  <meta charset="utf-8">
  <meta name="viewport" content="width=device-width, initial-scale=1">
  <title>My first page</title>
</head>
<body>
  <h1>Hello, Ada!</h1>
  <p>I am a web beginner.</p>
</body>
</html>
```

Expected browser change: Hello, Ada! is the heading; I am a web beginner. is the paragraph. The tab title is unchanged.

</details>

## Check yourself
1. Does title put a heading on the page?
   <details><summary>Answer</summary>No. It names the browser tab; h1 is the visible heading.</details>
2. Do you need the internet to open this file?
   <details><summary>Answer</summary>No. This file is stored on your computer.</details>
3. Which part contains the visible paragraph?
   <details><summary>Answer</summary>The body.</details>
4. Which command shows the installed Node version, and what should it print?
   <details><summary>Answer</summary>`node --version`, run in a terminal; it prints v26.13.1.</details>

## Common mistakes
| Symptom or error text | Cause | Fix |
|---|---|---|
| Source text appears or file ends .html.txt | Windows extensions are hidden, or wrong app opened it | Enable file extensions, rename to index.html and Open with a browser |
| Changes do not appear | Unsaved editor tab, or reloading another folder | Save every changed file; confirm the address; reload |
| Content looks unexpectedly nested | A closing tag is missing or nesting crossed | Match tags inside-out against the full HTML |
| `node : The term 'node' is not recognized as the name of a cmdlet, function, script file, or operable program.` (PowerShell wording) | Node is not installed, or the terminal was opened before the install | Finish Step 3, close VS Code completely, reopen it and open a new terminal; Linux archive users repeat the export line |
| `npm.ps1 cannot be loaded because running scripts is disabled on this system.` | PowerShell blocks the npm script launcher | Use `npm.cmd` and `npx.cmd`, as shown in Step 4 |
| `winget : The term 'winget' is not recognized` | winget is missing (older Windows 10) | Use the installer download of that step instead |

## Best practice
Use the HTML document skeleton, including the page language, so browsers and reading tools understand your document. Source: MDN: Basic HTML syntax https://developer.mozilla.org/en-US/docs/Learn_web_development/Core/Structuring_content/Basic_HTML_syntax

## Next lesson
[02. Text, links, images, lists](../phase-1-html-and-css/02-text-links-images-lists.md): A learning shelf with a heading hierarchy, an MDN link, a search icon, a bullet list and a numbered routine.

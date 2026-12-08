---
track: web
level: 101
phase: 2
phase_name: layout-and-javascript
lesson: 08
title: "JavaScript basics"
time: 90 min
prerequisites: [101.2.07]
versions: { browser: "current Edge/Chrome/Firefox", node: "26.13.1", npm: "11.20.0" }
verified: 2026-11-23 on Windows 11; smoke checks only
source: source/web/101-zero-to-hero/phase-2-layout-and-javascript/08-javascript-basics/
assets: []
---

# 08. JavaScript basics

## Why it matters
A recipe remembers quantities, chooses ingredients and repeats mixing steps. JavaScript gives a page the same abilities. Start with a small program printing a plan before changing the page.

## What you will build
A study plan running in the browser's **Console** (its program-message panel) and **Node.js** (a program that runs JavaScript outside the browser): a greeting, a decision, three topics and a session count.

## Before you start
- Time: 90 min. Two sittings; use the marked break in Steps.
- Complete lessons 01 to 07. Keep the [Web glossary](../../GLOSSARY.md) nearby.
- Tools: VS Code, a current Edge, Chrome or Firefox browser, and Node 26.13.1 with npm 11.20.0, all installed in [lesson 01](../phase-1-html-and-css/01-first-html-page.md#what-to-install). Step 2 checks Node again.
- Folder: code101/lesson08 (Step 1).
- Source (optional): `source/web/101-zero-to-hero/phase-2-layout-and-javascript/08-javascript-basics/` in https://github.com/Uee03/Code101, only to compare with your own folder; every file is shown in full below.

## Steps

### Step 1. Make and open your own folder
1. Open your user folder and then the **code101** folder from [lesson 01 Step 5](../phase-1-html-and-css/01-first-html-page.md#step-5-make-and-open-your-own-folder) (Windows: Win+E, address bar, `%USERPROFILE%`; macOS: Finder > Go > Home; Linux: Home).
2. Inside code101 create a new folder named **lesson08** (Windows: right-click > New > Folder; macOS: File > New Folder; Linux: New Folder).
3. In VS Code choose **File > Open Folder**, select code101/lesson08, then **Select Folder** (macOS: **Open**). If asked **Do you trust the authors of the files in this folder?**, choose **Yes, I trust the authors**.

Expected result: the Explorer's top folder is lesson08. Create every file as in lesson 01 Step 5: **New File** icon beside the top folder name, the exact file name, paste the full listing, **Ctrl+S** (macOS **Command+S**) until the tab's dot disappears.

### Step 2. Open a terminal and check Node
A **terminal** is a window for typing commands to your operating system, unlike the browser's Console for JavaScript. Node and npm were installed in [lesson 01 Steps 3 and 4](../phase-1-html-and-css/01-first-html-page.md#step-3-install-nodejs-it-includes-npm). **LTS** means Long-Term Support, a release line receiving extended fixes.

1. Choose **Terminal > New Terminal** (your lesson08 folder is open from Step 1); on Windows choose PowerShell if asked. If you installed Node after opening VS Code, close VS Code completely and reopen it first: old terminals do not see new **PATH** entries (PATH is the list of folders searched for commands). Text before > (or $ on macOS/Linux) is the **prompt**, not part of a command; never type it.
2. **Linux archive route only:** type this in every new terminal (ARM64 users write arm64):

**Folder: any (Linux x64)**
```bash
export PATH="$HOME/node-v26.13.1-linux-x64/bin:$PATH"
```
Expected result: no output.

3. Run the version checks:

**Folder: your lesson folder (Windows PowerShell; identical commands on macOS/Linux)**
```powershell
node --version
npm --version
```
Expected output from the pinned tools:
```text
v26.13.1
11.20.0
```

If Windows PowerShell blocks npm with `npm.ps1 cannot be loaded because running scripts is disabled on this system`, use **npm.cmd --version** (it prints **11.20.0**) and write **npm.cmd**/**npx.cmd** for every later npm/npx command, for example `npm.cmd install` and `npx.cmd tsc`. The full message and the reason are in lesson 01 Step 4; no execution-policy change is needed. macOS/Linux keep npm and npx.



### Step 3. Check the working folder
All terminal commands run in lesson08, the folder holding index.html. Use these recovery commands from any folder:

**Folder: any (Windows PowerShell)**
```powershell
Set-Location "$HOME\code101\lesson08"
Get-Location
```

**Folder: any (macOS/Linux)**
```bash
cd "$HOME/code101/lesson08"
pwd
```

Expected result: a path ending code101/lesson08. Windows adds a Path heading; usernames/separators vary. Never type the prompt > or $. Create files using the VS Code explorer, not terminal redirection.

**Break - end of sitting 1.** Node and npm work and your terminal is in lesson08. In sitting 2, write and run the study plan.

### Step 4. Write index.html
Create index.html directly in the lesson folder. Paste the full file and save. title names the tab; body supplies the page content.

**File: `index.html`**
```html
<!doctype html>
<html lang="en">
<head>
  <meta charset="utf-8">
  <meta name="viewport" content="width=device-width, initial-scale=1">
  <title>JavaScript practice</title>
  <script src="basics.js" defer></script>
</head>
<body>
  <h1>JavaScript practice</h1>
  <p>Open the browser console to see the practice plan.</p>
</body>
</html>
```

Expected result: the file appears at the exact path in the explorer; no unsaved dot remains.

### Step 5. Write basics.js
Create basics.js beside index.html. Paste and save; the script runs on browser load and can also run in Node.

**File: `basics.js`**
```javascript
const learner = "Ada";
let sessions = 2;
sessions = sessions + 1;
const ready = sessions >= 3;
function greeting(name) {
  return "Hello, " + name + "!";
}
console.log(greeting(learner));
if (ready === true) {
  console.log("Ready for practice");
} else {
  console.log("Plan one more session");
}
const topics = ["HTML", "CSS", "JavaScript"];
for (const topic of topics) {
  console.log("Study: " + topic);
}
console.log("Sessions: " + sessions);
```

Expected result: the file appears at the exact path in the explorer; no unsaved dot remains.

## Run it
Save all files. In your file manager open code101/lesson08 and right-click index.html > Open with > Edge, Chrome or Firefox (macOS: Open With); the address starts with file:///. After every edit, save in VS Code and reload the tab with **Ctrl+R** (macOS **Command+R**).

**Browser Console:** open DevTools with F12 (macOS Command+Option+I), select **Console**, then reload. The six lines below appear; browsers may add source links. Do not paste code into Console or bypass paste protection: the saved script runs when the page reloads.

**Node:** in the lesson08 terminal run:

**Folder: lesson08 (all operating systems)**
```powershell
node basics.js
```

Expected output (captured in Node; browser log lines match):
**Output**
```text
Hello, Ada!
Ready for practice
Study: HTML
Study: CSS
Study: JavaScript
Sessions: 3
```

**Expected browser result:** The tab reads JavaScript practice. The page shows JavaScript practice and Open the browser console to see the practice plan. The six output lines appear in Console, not as page text.

## How it works
**JavaScript** performs actions and makes decisions. A **variable** names a value. const prevents assigning a new value to that name; let permits reassignment. A **string** is quoted text, a **number** is a quantity, a **boolean** is true or false. One = assigns; >= compares greater-than-or-equal; === checks equality without automatic type conversion.

A **function** is a reusable group of instructions. name is its **parameter**, the local name for an incoming value; the variable `learner` supplies the **argument**, the actual passed value. **return** sends the result back. console.log(greeting(learner)) first calls greeting, then logs its result: inner call before outer call. + adds numbers or joins strings depending on the values.

A **condition** is a yes/no expression. if runs its **block**, instructions inside braces, when true; else runs the alternative. An **array** is an ordered collection in square brackets. for...of is a **loop**, repeating a block once per array item; topic receives each value in order.

A **console** shows program messages and lets you enter JavaScript. Browser **developer tools** include it. A **terminal** is a window for operating-system commands, not the browser console. **Node.js** is a **runtime**, a program running JavaScript outside the browser. node basics.js runs a file from the terminal's current folder. Node does not have the browser's page elements; lesson 09 explains how to change them. **npm** is the package manager bundled with Node; lesson 10 installs reusable code with it.

The HTML **script** element loads basics.js. **defer** waits until HTML is parsed (read into elements) before running it. This output-only program does not need page elements but uses a loading habit useful in lesson 09.

## Try it
Make the final count 2 sessions and choose the Plan one more session branch. Add TypeScript as the fourth topic. Predict the six original messages plus the new topic line before running.

**Separate exercise folder:** in your file manager, open code101, select your completed **lesson08** folder, copy and paste it beside the original, then rename the copy **lesson08-try**. In VS Code choose **File > Open Folder** and open that copy. If using the optional repository instead, copy the **starter** folder from this lesson's exercise folder and rename the copy **lesson08-try**; do not put starter inside another folder. The starter is identical to your finished lesson files.

Editable starter files follow in full. 

<details><summary>Starter files</summary>

**File: `basics.js` (starter)**
```javascript
const learner = "Ada";
let sessions = 2;
sessions = sessions + 1;
const ready = sessions >= 3;
function greeting(name) {
  return "Hello, " + name + "!";
}
console.log(greeting(learner));
if (ready === true) {
  console.log("Ready for practice");
} else {
  console.log("Plan one more session");
}
const topics = ["HTML", "CSS", "JavaScript"];
for (const topic of topics) {
  console.log("Study: " + topic);
}
console.log("Sessions: " + sessions);
```

**File: `index.html` (starter)**
```html
<!doctype html>
<html lang="en">
<head>
  <meta charset="utf-8">
  <meta name="viewport" content="width=device-width, initial-scale=1">
  <title>JavaScript practice</title>
  <script src="basics.js" defer></script>
</head>
<body>
  <h1>JavaScript practice</h1>
  <p>Open the browser console to see the practice plan.</p>
</body>
</html>
```

</details>

Choose Terminal > New Terminal. Check that the prompt ends lesson08-try. Recovery commands run from any folder: Windows PowerShell uses Set-Location "$HOME\code101\lesson08-try"; macOS/Linux uses cd "$HOME/code101/lesson08-try". Linux users repeat their Node PATH export if needed. Then run (Windows npm.cmd/npx.cmd if policy requires):

**Folder: lesson08-try (all operating systems)**
```powershell
node basics.js
```

For the browser exercise, open lesson08-try/index.html in the file manager. Save and reload after edits.

<details><summary>Solution</summary>

**File: `basics.js`**
```javascript
const learner = "Ada";
let sessions = 1;
sessions = sessions + 1;
const ready = sessions >= 3;
function greeting(name) {
  return "Hello, " + name + "!";
}
console.log(greeting(learner));
if (ready === true) {
  console.log("Ready for practice");
} else {
  console.log("Plan one more session");
}
const topics = ["HTML", "CSS", "JavaScript", "TypeScript"];
for (const topic of topics) {
  console.log("Study: " + topic);
}
console.log("Sessions: " + sessions);
```

**File: `index.html`**
```html
<!doctype html>
<html lang="en">
<head>
  <meta charset="utf-8">
  <meta name="viewport" content="width=device-width, initial-scale=1">
  <title>JavaScript practice</title>
  <script src="basics.js" defer></script>
</head>
<body>
  <h1>JavaScript practice</h1>
  <p>Open the browser console to see the practice plan.</p>
</body>
</html>
```

Expected Node output (captured from solution):
**Output**
```text
Hello, Ada!
Plan one more session
Study: HTML
Study: CSS
Study: JavaScript
Study: TypeScript
Sessions: 2
```

</details>

## Check yourself
1. Which declaration allows reassignment?
   <details><summary>Answer</summary>let.</details>
2. What does greeting return?
   <details><summary>Answer</summary>A string such as Hello, Ada!</details>
3. Why does Ready run?
   <details><summary>Answer</summary>sessions becomes 3, so sessions >= 3 is true.</details>
4. Does console.log write paragraphs?
   <details><summary>Answer</summary>No. It writes console messages.</details>

## Common mistakes
| Symptom or error text | Cause | Fix |
|---|---|---|
| `Error: Cannot find module '<project>\basics.js'` | node basics.js was run from a folder without that file | Run Get-Location (macOS/Linux: pwd); return to lesson08 with the Step 3 command, then retry |
| node : The term 'node' is not recognized as the name of a cmdlet, function, script file, or operable program. | Node is not available in this terminal | Finish [lesson 01 Step 3](../phase-1-html-and-css/01-first-html-page.md#step-3-install-nodejs-it-includes-npm) and reopen VS Code; Linux archive users repeat the PATH export |
| npm.ps1 cannot be loaded because running scripts is disabled on this system. | PowerShell blocked the script launcher | Use npm.cmd / npx.cmd as shown beside the first npm command |
| `SyntaxError: Unexpected end of input` | A closing function brace was removed | Compare the greeting function and restore its closing } |
| `TypeError: Assignment to constant variable.` | sessions was changed from let to const | Use let for the reassigned sessions name |
| Old output after an edit | basics.js is unsaved | Save the tab, then rerun node basics.js; browser users reload Console |

`<project>` stands for the folder where you ran the command, not text to type. Error excerpts omit stack traces; the node-not-found row is PowerShell wording (other shells differ).

## Best practice
Use const by default and let only for values you reassign. Source: MDN: Grammar and types https://developer.mozilla.org/en-US/docs/Web/JavaScript/Guide/Grammar_and_types#declarations

## Next lesson
[09. The DOM and events](../phase-3-typescript-and-project/09-dom-and-events.md): A button-driven counter starting at Clicks: 0 and updating on each press.

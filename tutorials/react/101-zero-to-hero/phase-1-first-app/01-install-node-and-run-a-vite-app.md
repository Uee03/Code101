---
track: react
level: 101
phase: 1
phase_name: first-app
lesson: 01
title: "Install Node, create a Vite React app and run it"
time: 75 min
prerequisites: [web.101]
versions: { node: "26.13.1", npm: "11.20.0", react: "19.3.1", vite: "8.3.8", typescript: "5.9.3" }
verified: 2026-12-06 on Windows 11, Node 26.13.1 (run by the maintainer)
source: source/react/101-zero-to-hero/phase-1-first-app/01-install-node-and-run-a-vite-app/
assets: []
---

# 01. Install Node, create a Vite React app and run it


## What you will be able to do
By the end of this lesson you will be able to:
- check that Node and npm are installed and say what each one is for;
- create a Vite and React project file by file and say what each file does;
- start the development server, open the page and see an edit appear without reloading;
- stop the server and start it again.

## Recap
None, this is the start of the React track. You need the finished **Web 101** track (HTML, CSS, JavaScript, TypeScript, `fetch`, modules); this lesson only reminds you of the Node part.

## Why it matters
Think of a restaurant kitchen. You (the cook) write recipes, and a helper turns them into plates and carries them to the table. In a React project your files are the recipes, **Vite** is the helper that turns them into a page the browser understands, and **Node** is the kitchen in which the helper works. Before you can write a single component you need the kitchen and the helper, so this lesson sets them up.

## What you will build
A project folder named `react-app` that shows a page with the heading "Hello, React" and one sentence. You keep this same folder for lessons 01 to 11 and add to it in every lesson.

## Before you start
- Time: 75 minutes for a first-timer (setup lessons are long; take a break after Step 5).
- Finished Web 101. In particular you used Node, npm and TypeScript in [Web 101 lesson 08](../../../web/101-zero-to-hero/phase-2-layout-and-javascript/08-javascript-basics.md) and [lesson 10](../../../web/101-zero-to-hero/phase-3-typescript-and-project/10-typescript-first-steps.md). The words module, import, export and type annotation are not explained again.
- Folder: this lesson creates `code101/react-app` inside your user folder (`%USERPROFILE%\code101\react-app` on Windows, `~/code101/react-app` on macOS and Linux). Lessons 02 to 11 continue in it.
- Source pack (optional): every file is shown in full, see [How to get the source](../../README.md#how-to-get-the-source-optional). This lesson's folder is `source/react/101-zero-to-hero/phase-1-first-app/01-install-node-and-run-a-vite-app/`.
- Glossary: keep [the React glossary](../../GLOSSARY.md) nearby.

### What to install
| Tool | Version | Why you need it | Install | Check and expected output | Download |
|---|---|---|---|---|---|
| **Node.js** (includes npm) | Node 26.13.1, npm 11.20.0 (any 26.x works) | Runs Vite, the TypeScript compiler and npm | Step 1 below (Windows `winget`, macOS `.pkg` or `brew`, Linux archive) | `node --version` prints `v26.13.1`; `npm --version` prints `11.20.0` | https://nodejs.org/en/download/archive/v26.13.1 |
| **VS Code** | any current release | Editor with a built-in terminal | Windows: `winget install --id Microsoft.VisualStudioCode -e`; macOS: `brew install --cask visual-studio-code`; Linux: the `.deb` or `.rpm` from the download page | `code --version` prints a version number on its first line (the `code` command may need a new terminal) | https://code.visualstudio.com/download |
| **A browser** | current Edge, Chrome or Firefox | Shows the page and its developer tools | Already installed on most machines | Open any page | https://www.microsoft.com/edge, https://www.google.com/chrome, https://www.mozilla.org/firefox |

No editor extension and no editor setting is needed for this track. Everything else (React, Vite, TypeScript) is installed per project by `npm install` in Step 7.

## Steps

### Step 1. Open a terminal, check Node and install it if needed
A **terminal** is a text window where you type commands. Open VS Code (no folder yet) and choose **Terminal > New Terminal**. On Windows the shell is **PowerShell** (if a menu asks which shell, choose PowerShell). The last characters of the line (the **prompt**) show the folder you are in. Do not type the `>`, `$` or `%` signs of the prompt.

1. Type the two commands below and press Enter after each.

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
**Node** runs JavaScript outside the browser. **npm** is the program that downloads other people's code (a **package**) into your project. If both commands print a version that starts with `v26` and `11`, skip to Step 2. If a command is not found, or Node's first number is below 26, install Node as follows (choose **one** route for your system).

2. Install Node.
   - **Windows, command route (PowerShell):**
     **Folder: any (Windows PowerShell)**
     ```powershell
     winget install --id OpenJS.NodeJS.LTS --version 26.13.1 -e
     ```
     Expected result: winget downloads the installer and ends with `Successfully installed`. Approve the administrator prompt if Windows shows one.
   - **Windows, installer route:** open https://nodejs.org/en/download/archive/v26.13.1, download `node-v26.13.1-x64.msi` (on an ARM PC `node-v26.13.1-arm64.msi`), open it, click **Next**, accept the licence, keep the default folder and the **npm** and **Add to PATH** features, then **Next > Install > Finish**.
   - **macOS, installer route:** from the same page download `node-v26.13.1.pkg`, open it, click **Continue**, accept the licence, **Install**, enter your Mac password, **Close**.
   - **macOS, Homebrew route:** `brew install node@26`. It installs the newest 26.x release (any 26.x works) and prints a line that starts with `echo` or `export` to add Node to your PATH; run that line.
   - **Linux (Ubuntu, Debian and others, x64):**

     **Folder: any (Linux)**
     ```bash
     curl -fsSLO https://nodejs.org/dist/v26.13.1/node-v26.13.1-linux-x64.tar.xz
     tar -xJf node-v26.13.1-linux-x64.tar.xz -C "$HOME"
     echo 'export PATH="$HOME/node-v26.13.1-linux-x64/bin:$PATH"' >> "$HOME/.bashrc"
     ```
     Expected result: no output. On an ARM64 PC write `arm64` instead of `x64` in the three places. If your shell is zsh, write `.zshrc` instead of `.bashrc`.
3. **Close the terminal and open a new one**: old terminals do not see new programs (the list of folders the computer searches for commands, the **PATH**, is read when a terminal starts). Run the two commands from sub-step 1 again. Expected output: `v26.13.1` and `11.20.0`.

If Windows PowerShell prints `npm.ps1 cannot be loaded because running scripts is disabled on this system`, type `npm.cmd` instead of `npm` (and `npx.cmd` instead of `npx`) everywhere in this track. You do not need to change the execution policy.

### Step 2. Make the project folder and open it
1. Make the folders. This creates `code101` if it does not exist and `react-app` inside it.

**Folder: any (Windows PowerShell)**
```powershell
New-Item -ItemType Directory -Force "$HOME\code101\react-app" | Out-Null
Set-Location "$HOME\code101\react-app"
```

**Folder: any (macOS and Linux)**
```bash
mkdir -p "$HOME/code101/react-app"
cd "$HOME/code101/react-app"
```
Expected result: no output; the prompt now ends with `react-app`.

2. In VS Code choose **File > Open Folder**, select `react-app` inside `code101` and click **Select Folder** (macOS: **Open**). If VS Code asks whether you trust the authors, choose **Yes, I trust the authors** (it is your own folder).
3. Open a new terminal (**Terminal > New Terminal**). A terminal opened inside an open folder starts in that folder.

Expected result: the prompt ends with `react-app`, and the VS Code Explorer (the left panel) shows `react-app` as its top folder with nothing inside. If the prompt ends with something else, run the `Set-Location` or `cd` line from sub-step 1 in that terminal.

### Step 3. A look at the official generator (optional, 5 minutes)
Vite has a generator, `create-vite`, that writes a starter project for you. This course does not use its output, because writing each file yourself shows why every file exists and fixes every version. You may run it once in a **throw-away** folder named `scratch` next to `react-app` to see what it makes. Never run it inside `react-app`.

1. Go to the parent folder of `react-app`.

**Folder: any (Windows PowerShell)**
```powershell
Set-Location "$HOME\code101"
```

**Folder: any (macOS and Linux)**
```bash
cd "$HOME/code101"
```

2. Run the generator with every answer given on the command line, so it asks no questions about the project. `--template react-ts` means "React with TypeScript" and `--no-interactive` means "do not ask anything".

**Folder: `code101`**
```powershell
npm create vite@latest scratch -- --template react-ts --no-interactive
```
The extra `--` is required: it hands the words after it to `create-vite` instead of to npm. The first time, npm may print `Need to install the following packages: create-vite@...` and `Ok to proceed? (y)`: type `y` and press Enter. Typical result (versions and wording change): a line `create-vite v...`, a line `Scaffolding project in ...\code101\scratch...` and a hint to run `cd scratch`, `npm install` and `npm run dev`. **Do not run those hints.** The folder `scratch` now holds, among others, `package.json`, `index.html`, `vite.config.ts`, `tsconfig*.json`, a `public` folder and a `src` folder (the exact list and the sample code change between versions).

3. If you prefer the questions, run `npm create vite@latest` without any words after it and answer like this. The questions differ slightly between `create-vite` versions; for any question not in the table choose the first or the **No** option, and never choose to install and start now.

| Question (typical wording) | Your answer |
|---|---|
| `Project name:` | type `scratch`, press Enter |
| `Select a framework:` | arrow keys to **React**, Enter |
| `Select a variant:` | **TypeScript**, Enter (not "TypeScript + React Compiler", not "JavaScript") |
| `Which linter to use?` (only in newer versions) | **Oxlint** (the first option), Enter |
| `Add Vite DevTools?` (only in newer versions) | **No**, Enter |
| `Install with npm and start now?` | **No**, Enter |

4. Look at the files in the Explorer or with `Get-ChildItem scratch` (macOS and Linux: `ls scratch`), then delete the folder. Check that your terminal is in `code101` before deleting.

**Folder: `code101`**
```powershell
Remove-Item -Recurse -Force .\scratch
```

**Folder: `code101` (macOS and Linux)**
```bash
rm -rf ./scratch
```
Expected result: `scratch` is gone; `react-app` is untouched.

### Step 4. Write package.json
In the VS Code Explorer, hover over the `react-app` row and click **New File** (the page icon with a plus). Name it exactly `package.json`. Paste the content below and save with **Ctrl+S** (macOS **Command+S**). A dot on the editor tab means the file is not saved yet.

**File: `package.json`**
```json
{
  "name": "react-app",
  "private": true,
  "version": "1.0.0",
  "type": "module",
  "scripts": {
    "dev": "vite",
    "build": "tsc -b && vite build",
    "preview": "vite preview"
  },
  "dependencies": {
    "react": "19.3.1",
    "react-dom": "19.3.1"
  },
  "devDependencies": {
    "@types/react": "19.3.0",
    "@types/react-dom": "19.3.0",
    "@vitejs/plugin-react": "6.3.0",
    "typescript": "5.9.3",
    "vite": "8.3.8"
  }
}
```
Expected result: the file appears in the Explorer without a dot on its tab.

A `package.json` is the project's **manifest**: its name, its commands (**scripts**) and its packages. The numbers are exact on purpose: everyone gets the same versions. TypeScript is 5.9.3 here (Web 101 used 7.0.2) because the larger projects that follow use tools that officially support the 5.x compiler; the language you learned is the same. `dependencies` are packages the finished page needs; `devDependencies` are tools only for you while you build. You change none of these lines:

| Key | Meaning |
|---|---|
| `name`, `version` | The project's name and its own version number |
| `private: true` | Stops you from publishing the project to npm by accident |
| `type: "module"` | Files use `import` and `export`, as in Web 101 |
| `scripts.dev` | `npm run dev` starts the Vite dev server |
| `scripts.build` | `npm run build` type-checks with `tsc -b`, then builds with `vite build` into `dist` |
| `scripts.preview` | `npm run preview` serves the built `dist` folder locally |
| `dependencies` | `react` (components) and `react-dom` (draws them in the browser) |
| `devDependencies` | `@types/react` and `@types/react-dom` (TypeScript types), `@vitejs/plugin-react` (lets Vite read JSX), `typescript`, `vite` |

### Step 5. Write the Vite and TypeScript settings
Create these five files, each in the `react-app` folder, one at a time, and save each. They are settings, not code you will change often.

**File: `vite.config.ts`**
```typescript
import { defineConfig } from 'vite';
import react from '@vitejs/plugin-react';

export default defineConfig({
  plugins: [react()],
  server: { host: 'localhost', port: 5173, strictPort: true },
});
```

**File: `tsconfig.json`**
```json
{
  "files": [],
  "references": [
    { "path": "./tsconfig.app.json" },
    { "path": "./tsconfig.node.json" }
  ]
}
```

**File: `tsconfig.app.json`**
```json
{
  "compilerOptions": {
    "target": "ES2022",
    "lib": ["ES2022", "DOM", "DOM.Iterable"],
    "module": "ESNext",
    "moduleResolution": "Bundler",
    "isolatedModules": true,
    "verbatimModuleSyntax": true,
    "noEmit": true,
    "strict": true,
    "skipLibCheck": true,
    "jsx": "react-jsx",
    "types": ["vite/client"],
    "tsBuildInfoFile": "./node_modules/.tmp/tsconfig.app.tsbuildinfo"
  },
  "include": ["src"]
}
```

**File: `tsconfig.node.json`**
```json
{
  "compilerOptions": {
    "target": "ES2022",
    "lib": ["ES2022"],
    "module": "ESNext",
    "moduleResolution": "Bundler",
    "isolatedModules": true,
    "verbatimModuleSyntax": true,
    "noEmit": true,
    "strict": true,
    "skipLibCheck": true,
    "tsBuildInfoFile": "./node_modules/.tmp/tsconfig.node.tsbuildinfo"
  },
  "include": ["vite.config.ts"]
}
```

**File: `.gitignore`**
```text
node_modules
dist
.env
*.log
*.tsbuildinfo
```
Expected result: five new files in the Explorer, none with an unsaved dot. (The `.gitignore` name starts with a dot on purpose.)

What the settings mean. You change none of them in this track.

| File and key | Meaning |
|---|---|
| `vite.config.ts` `plugins: [react()]` | Teaches Vite to read JSX and to refresh the page when you save |
| `server.host: 'localhost'` | The dev server answers only on this computer, not on your network |
| `server.port: 5173` | The address is `http://localhost:5173/` |
| `server.strictPort: true` | If 5173 is busy, stop with an error instead of silently using another port |
| `tsconfig.json` | Only lists the two real settings files (`references`); `tsc -b` follows them |
| `target`, `lib` | Which JavaScript version and which built-in browser types TypeScript knows |
| `module: ESNext`, `moduleResolution: Bundler` | Imports work as Vite resolves them |
| `isolatedModules`, `verbatimModuleSyntax` | Each file must stand alone; type-only imports are written `import type` (you will see this from lesson 03) |
| `noEmit: true` | `tsc` only checks types; Vite makes the browser files |
| `strict: true` | All the careful type checks you learned in Web 101 |
| `skipLibCheck: true` | Do not re-check the type files inside `node_modules` |
| `jsx: "react-jsx"` | JSX works without `import React` |
| `types: ["vite/client"]` | Types for `import './styles.css'` and similar imports |
| `tsBuildInfoFile` | Where `tsc -b` keeps its cache (inside `node_modules`) |
| `include: ["src"]` and `["vite.config.ts"]` | Which files each settings file checks |
| `.gitignore` | Tells Git to skip `node_modules`, `dist`, `.env` (secrets, never commit it), logs and TypeScript cache files |

### Step 6. Write index.html and the three source files
`index.html` goes in `react-app` itself. Then make a folder `src` (hover the top folder, **New Folder**) and create `main.tsx`, `App.tsx` and `styles.css` inside it.

**File: `index.html`**
```html
<!doctype html>
<html lang="en">
  <head>
    <meta charset="UTF-8" />
    <meta name="viewport" content="width=device-width, initial-scale=1.0" />
    <title>Reading list</title>
  </head>
  <body>
    <div id="root"></div>
    <script type="module" src="/src/main.tsx"></script>
  </body>
</html>
```

**File: `src/main.tsx`**
```tsx
import { StrictMode } from 'react';
import { createRoot } from 'react-dom/client';
import App from './App';
import './styles.css';

createRoot(document.getElementById('root')!).render(
  <StrictMode>
    <App />
  </StrictMode>,
);
```

**File: `src/App.tsx`**
```tsx
export default function App() {
  return (
    <main>
      <h1>Hello, React</h1>
      <p>This page is drawn by a function called App.</p>
    </main>
  );
}
```

**File: `src/styles.css`**
```css
body {
  font-family: system-ui, sans-serif;
  margin: 0;
}

main {
  max-width: 40rem;
  margin: 0 auto;
  padding: 1rem;
}
```
Expected result: `src` holds three files and the project folder holds `index.html` plus the files from Steps 4 and 5. Files that contain JSX (the HTML-like syntax you meet in lesson 02) end in `.tsx`, plain TypeScript ends in `.ts`.

### Step 7. Install the packages
Check first that all files from Steps 4 to 6 are saved (no dot on any editor tab). Then in the VS Code terminal, whose prompt must end in `react-app`:

**Folder: `react-app` (Windows PowerShell, macOS and Linux: identical command)**
```powershell
npm install
```
Expected result: after some seconds to a minute npm prints a summary such as `added 70 packages` (the number varies; it may also print `npm warn` lines about deprecations, which you can ignore) and the Explorer gains a `node_modules` folder (all downloaded code) and a `package-lock.json` file (the exact versions npm chose). Do not edit either one and do not copy them to other folders: `npm install` creates them, and the course pack leaves them out for that reason.

If it fails: `npm error code ENOENT` and `Could not read package.json` mean the terminal is in the wrong folder (Step 2); `npm error code ENOTFOUND` or `ETIMEDOUT` (typical messages) mean npm cannot reach the internet, so check your connection or proxy and run the command again; `npm error code EJSONPARSE` means `package.json` has a typo, so compare it with Step 4.

### Step 8. Start the development server
The **dev server** is a program that serves your project to the browser and updates the page when you save. Run it:

**Folder: `react-app` (Windows PowerShell, macOS and Linux: identical command)**
```powershell
npm run dev
```
Typical output (timing and wording can differ):
```text
  VITE v8.3.8  ready in 412 ms

  ➜  Local:   http://localhost:5173/
  ➜  Network: use --host to expose
```
Open the page: hold **Ctrl** (macOS **Command**) and click the `Local` address, or type `http://localhost:5173/` into the address bar of your browser. Expected result: a white page with the large heading **Hello, React** and, below it, the sentence "This page is drawn by a function called App.". The terminal stays busy: that is the server working. Do not type in it and do not close it; open a second terminal (**Terminal > New Terminal**) when you need a command line.

Optional second check, in that second terminal, without a browser:

**Folder: any (Windows PowerShell)**
```powershell
(Invoke-WebRequest http://localhost:5173/ -UseBasicParsing).StatusCode
```
Expected output: `200`.

**Folder: any (macOS and Linux)**
```bash
curl -I http://localhost:5173/
```
Expected output: a first line `HTTP/1.1 200 OK`.

If the terminal prints `Error: Port 5173 is already in use` (typical message), another program holds the port (often an older `npm run dev`). Find and stop it:

**Folder: any (Windows PowerShell)**
```powershell
Get-NetTCPConnection -LocalPort 5173 -State Listen | Select-Object OwningProcess
Stop-Process -Id <the number printed above>
```

**Folder: any (macOS and Linux)**
```bash
lsof -i :5173
kill <the PID printed above>
```
Then run `npm run dev` again. If the page stays blank or the terminal prints a red error, read its first line and compare your files with Steps 4 to 6.

### Step 9. Change a file and watch the page update
In `src/App.tsx` change `Hello, React` to `Hello, world`, save with Ctrl+S (macOS Command+S), and look at the browser without clicking anything. Expected result: the heading changes within a moment, without a reload of the whole page. Change it back to `Hello, React` and save.

### Step 10. Stop and start the server
Click inside the terminal that runs the server and press **Ctrl+C** (also on macOS). On Windows PowerShell it may ask `Terminate batch job (Y/N)?`: type `y` and press Enter. Expected result: the server stops and the prompt returns; reloading the browser page now shows an error page, because nothing answers on port 5173. Start the server again with `npm run dev` and reload the page: the heading returns.

## Run it
You already ran the server in Step 8. To prove that the project also builds for production, stop the server (Step 10) and run:

**Folder: `react-app` (Windows PowerShell, macOS and Linux: identical command)**
```powershell
npm run build
```
Typical result: a few lines naming `dist/index.html` and `dist/assets/...` files with sizes. The numbers differ on your machine; no line should say `error`.

## How it works
1. `index.html` is the only page. It has an empty `<div id="root">` and a `<script type="module" src="/src/main.tsx">` line that loads your code.
2. `src/main.tsx` imports `createRoot` from `react-dom/client`, finds the empty div with `document.getElementById('root')` and asks React to draw `<App />` inside it. The `!` after the call is TypeScript's **non-null assertion**: you promise the element exists (it does, in `index.html`), otherwise TypeScript would complain that it might be `null`.
3. `App` is a **component**: a function that returns a description of what the page should look like. The tag-like text it returns is **JSX** (lesson 02).
4. `StrictMode` is a helper wrapper that makes React run some checks twice while you develop, to expose mistakes early. It does nothing in the finished site.
5. `import './styles.css'` makes Vite include the stylesheet. Vite is the **dev server**: it serves your files, converts TypeScript and JSX to JavaScript the browser understands, and pushes changes to the page when you save (**hot reload**).
6. `npm run dev` runs the `dev` script from `package.json`, which runs `vite`. `npm run build` runs `tsc -b` (the type check) and then `vite build`, which writes the finished site into a `dist` folder.
7. The `tsconfig` files tell TypeScript how strict to be and where your files are; `strict: true` switches on all the careful checks you learned in Web 101.

**Common misconception:** "React is a programming language." It is not. React is a JavaScript **library** (packages of ready-made code). You write TypeScript, and React is code you call.

## Try it
Starter: `exercise/starter/src/App.tsx` (a copy of the finished `App.tsx` with two TODO comments).
1. **Guided.** Open `src/App.tsx` in your project. Follow the two TODOs: put your own name in the heading and add a second paragraph about what you want to build with React. Expected result: the browser shows your heading and two paragraphs after you save.
2. **Change.** Add a third paragraph and a level-2 heading (`h2`) above it. Expected result: the page shows the new heading and text; the heading is smaller than the `h1`.
3. **Stretch (optional).** Open `src/styles.css` and make the page background light yellow and the text color dark brown. There is no single right answer; check that the text is still easy to read.

<details><summary>Solution</summary>

**File: `exercise/solution/src/App.tsx`**
```tsx
export default function App() {
  return (
    <main>
      <h1>Hello, Ada</h1>
      <p>This page is drawn by a function called App.</p>
      <p>I want to build a small reading list.</p>
    </main>
  );
}
```
The heading and the new paragraph are just more text inside the same `main` element. Rungs 2 and 3 are small edits of the same file and of `styles.css`.

</details>

## Check yourself
1. What is the difference between Node and npm? <details><summary>Answer</summary>Node runs JavaScript outside the browser; npm downloads packages into your project.</details>
2. Which file lists the packages the project needs? <details><summary>Answer</summary><code>package.json</code> (and <code>package-lock.json</code> records the exact versions chosen).</details>
3. You press Ctrl+C in the terminal and the browser stops updating. Why? <details><summary>Answer</summary>Ctrl+C stopped the Vite dev server that pushes changes; start it again with <code>npm run dev</code>.</details>
4. Predict: you delete the `node_modules` folder and run `npm run dev`. What happens, and what fixes it? <details><summary>Answer</summary>The command fails because `vite` is missing (typical message: <code>'vite' is not recognized as an internal or external command</code>). Run <code>npm install</code> again.</details>

## Common mistakes
| Symptom or error text | Cause | Fix |
|---|---|---|
| `npm : The term 'npm' is not recognized as the name of a cmdlet...` (typical message) | Node is not installed, or the terminal was opened before installing | Install Node (Step 1), close the terminal and open a new one |
| `npm.ps1 cannot be loaded because running scripts is disabled on this system` | PowerShell blocks script files | Use `npm.cmd` and `npx.cmd` instead of `npm` and `npx` |
| `npm error code ENOENT` ... `Could not read package.json` (typical message) | The terminal is in the wrong folder | Check the prompt ends with `react-app`; use the `Set-Location` or `cd` line from Step 2 |
| `Error: Port 5173 is already in use` (typical message) | Another server (maybe an old terminal) uses the port, and `strictPort` forbids another port | Stop the other one with Ctrl+C in its terminal, or find and stop it with the commands in Step 8, then start again |
| A blank white page and red text in the browser console | A typo or an unsaved file | Save every file (no dot on the tabs); compare with the listing; read the first line of the red message |
| You typed the `>` of the prompt | The prompt is not part of the command | Type only the command that follows it |

## Best practice
Pin exact package versions in `package.json` and let `npm install` create the lock file, so every machine builds the same project. Source: npm documentation, `package.json` and `package-lock.json` https://docs.npmjs.com/cli/v11/configuring-npm/package-lock-json

## Going further
- Vite guide: https://vite.dev/guide/
- React, Quick Start: https://react.dev/learn

## Summary
- You checked Node and npm and said what each does.
- You wrote every file of a Vite and React project and installed its packages with `npm install`.
- You started the dev server, saw the page and watched a saved edit appear.
- You stopped and restarted the server and built the site once.

## Next lesson
02. JSX and components: you write your own components and learn the rules of JSX.

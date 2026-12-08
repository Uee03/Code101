---
track: angular
level: 101
phase: 1
phase_name: first-app
lesson: 01
title: "Install Node and the Angular CLI, create and run your first app"
time: 75 min
prerequisites: [web-101.3.10, web-101.3.11]
versions: { node: "26.13.1 (any ^22.22.3, ^24.15.0 or ^26.0.0 works)", npm: "11.20.0", angular: "22.3.0", angular-cli: "22.3.0", typescript: "6.0.3", rxjs: "7.8.2" }
verified: 2026-12-06 on Windows 11, Node 26.13.1
source: source/angular/101-zero-to-hero/phase-1-first-app/01-install-node-and-first-app/
assets: [ui/check-circle]
---

# 01. Install Node and the Angular CLI, create and run your first app


## What you will be able to do
By the end of this lesson you will be able to:
- Install Node.js and check the installed versions in a terminal.
- Create an Angular project with the Angular CLI without installing the CLI globally.
- Start the development server, open the app in the browser and see a saved edit appear.
- Explain in one sentence what Node, npm, the CLI and the development server each do.

## Recap
None in this track, this is the start. Two quick questions from Web 101 that you need today:
1. What is a terminal and how do you move into a folder? <details><summary>Answer</summary>A terminal is a text window where you type commands; `cd folder-name` moves into a folder and the text before `>` or `$` shows where you are.</details>
2. In Web 101 lesson 10 you wrote TypeScript. What turns it into JavaScript the browser understands? <details><summary>Answer</summary>The TypeScript compiler. In Angular the build tool runs it for you, so you never run `tsc` by hand.</details>

## Why it matters
Think of Angular as a prefabricated house kit. A plain HTML page is a pile of bricks: you can build anything, but you place every brick yourself. Angular gives you walls, doors and wiring that already fit together (components, routing, forms, HTTP), and a **command line tool** that unpacks the kit and checks the building for you. Before you build, you need a workshop: Node.js, the engine that runs developer tools on your computer, and a project folder the tool prepared.

## What you will build
A tiny page that shows the heading "My first Angular app" and a short paragraph. It is small on purpose: the goal is to see the whole loop once (create, run, edit, save, see the change, build).

## Before you start
- Web 101 finished (lessons 03, 08, 10 and 11 matter most: HTML, JavaScript, TypeScript and `npm`).
- A computer with Windows 10 or 11, macOS or Linux, about 1 GB of free disk space, and internet access: the CLI and the Angular packages are downloaded (several hundred megabytes on the first run). Time: about 75 minutes for a first-timer, most of it waiting for downloads.
- **Source pack (optional):** every file is shown in full, so you can type everything. You only need the download for the Try it starter files; see [Get the optional source](../../README.md#get-the-optional-source). This lesson's folder: `source/angular/101-zero-to-hero/phase-1-first-app/01-install-node-and-first-app/`.

### What to install
Install these once for the whole track. Lessons 02 to 12 only check them.

| Tool | Version the lessons use | Why you need it | Install (Windows PowerShell) | Install (macOS) | Install (Linux) | Check it | Download page |
|------|------------------------|-----------------|------------------------------|-----------------|-----------------|----------|---------------|
| **Node.js** (includes **npm**) | 26.13.1. Angular 22 also accepts any `22.x` from 22.22.3, any `24.x` from 24.15.0 and any `26.x` | Runs the Angular build tools and the development server; npm downloads packages | `winget install --id OpenJS.NodeJS.LTS --exact` (or the `.msi` from the download page) | The `.pkg` from the download page (or `brew install node`) | `nvm`, the commands on the download page (choose Linux, nvm, npm), then `nvm install 26` | `node --version` prints `v26.13.1` (or another accepted version); `npm --version` prints `11.20.0` (any 11.x) | https://nodejs.org/en/download |
| **A code editor** (VS Code, used in Web 101) | any current release | Edit the files | `winget install --id Microsoft.VisualStudioCode --exact` | `brew install --cask visual-studio-code` | https://code.visualstudio.com/docs/setup/linux | `code --version` prints three lines (version, commit, architecture) | https://code.visualstudio.com/download |
| **A current browser** (Chrome, Edge or Firefox) | current | Runs the app you build | already installed on most systems | already installed (Safari also works) | already installed | open any web page | - |
| **Angular CLI** | 22.3.0 | Creates the project, serves it and builds it | **Do not install it.** Lesson steps run it through `npx` (a tool that comes with npm). | same | same | not applicable | https://angular.dev/tools/cli/setup-local |

After any install, **close the terminal and open a new one**: a terminal that was open during the install does not see the new program. If the Node version your install gives you is not in the "accepted" list above, Angular will refuse to start; install one of the accepted lines (Step 2).

Optional, once: in VS Code open **Extensions** (Ctrl+Shift+X, on macOS Cmd+Shift+X), search `Angular Language Service` (id `Angular.ng-template`) and click **Install**. It adds template error checking and completion to the editor.

## Steps

### Step 1. Open a terminal and check whether Node is installed
**Where: any folder.** Open a terminal. Windows: press the Windows key, type `PowerShell` (or `Terminal`) and press Enter. macOS: press Cmd+Space, type `Terminal`, press Enter. Linux: open your terminal app. Type these two lines, pressing Enter after each:
```text
node --version
npm --version
```
If you see two version numbers and the first one is accepted (see the table above), Node is installed: skip Step 2. If you see an error such as `node : The term 'node' is not recognized as the name of a cmdlet, function, script file, or operable program` (Windows PowerShell), `zsh: command not found: node` (macOS) or `bash: node: command not found` (Linux), or the version is not accepted, continue with Step 2.

**What these are.** **Node.js** is a program that runs JavaScript outside the browser; Angular's tools are written for it. **npm** (Node package manager) comes with Node and downloads libraries (called **packages**) from the public registry at npmjs.com.

Expected result (typical, your numbers may differ slightly):
```text
v26.13.1
11.20.0
```

### Step 2. Install Node.js (skip if Step 1 showed an accepted version)
Angular 22 accepts Node `^22.22.3`, `^24.15.0` or `^26.0.0` (see https://angular.dev/reference/versions). This course used 26.13.1. Pick **one** of these ways for your system:
- **Windows (PowerShell), command line:** run `winget install --id OpenJS.NodeJS.LTS --exact` and accept any prompt with `Y`. Windows may show a permission window: choose **Yes**.
- **Windows or macOS, installer:** open https://nodejs.org/en/download, choose the **Node.js** `v26` or `v24` release for your system, download the installer (`.msi` on Windows, `.pkg` on macOS), double-click it and accept the defaults on every screen.
- **macOS, Homebrew:** if you already use Homebrew, run `brew install node`.
- **Linux:** open https://nodejs.org/en/download, choose **Linux**, **nvm** and **npm**, and run the commands the page shows in your terminal. Then close and reopen the terminal and run `nvm install 26`. Do not use `sudo apt install nodejs` unless `node --version` afterwards prints an accepted version: distribution packages are often too old for Angular 22.

Then **close the terminal and open a new one**: old terminals do not see the new program. Run the two commands from Step 1 again. Expected: two version numbers, the first one accepted. If `node` is still not found, the installer did not add Node to the PATH (the list of folders the terminal searches): reboot once, or run the installer again and keep the option "Add to PATH" ticked.

> **Windows PowerShell trap.** If `npm` prints `npm.ps1 cannot be loaded because running scripts is disabled on this system`, PowerShell is blocking the helper script. Fix it once for your own user (no administrator needed): run `Set-ExecutionPolicy -Scope CurrentUser -ExecutionPolicy RemoteSigned`, answer `Y`, close the terminal, open a new one and run `npm --version` again. If you prefer not to change the policy, type `npm.cmd` instead of `npm` (and `npx.cmd` instead of `npx`) in every command of this course.

### Step 3. Make a folder for the course
**Where: your user folder.** `mkdir` makes a folder and `cd` moves into it. Windows PowerShell:
```powershell
cd $HOME
mkdir code101\angular
cd code101\angular
```
macOS and Linux (Terminal):
```bash
mkdir -p ~/code101/angular
cd ~/code101/angular
```
Check where you are: run `pwd` (macOS, Linux) or `Get-Location` (Windows PowerShell). Expected: a path ending in `code101/angular` (`code101\angular` on Windows). If you get lost, `cd` to the folder by its full path again (`cd ~/code101/angular`, or `cd $HOME\code101\angular` on Windows). Every project of this track lives in this folder.

### Step 4. Create the project with the CLI
The **Angular CLI** (command line interface) is the program with the command `ng`. It creates projects, starts the development server and builds the app. Many guides tell you to install it globally (`npm install -g @angular/cli`). We do not, for two reasons: a global install is one version for every project on your computer, and it changes your machine. Instead `npx` downloads the exact version we name, runs it once, and leaves nothing behind.

**Where: `code101/angular`, in the terminal you used in Step 3** (check with `pwd` or `Get-Location`). Type this as **one line** (a very long line is normal; do not press Enter in the middle):
```text
npx --yes -p @angular/cli@22.3.0 ng new tasks-first --routing --style=css --ssr=false --skip-git --skip-tests --ai-config=none --package-manager=npm --defaults
```
What each part means:

| Part | Meaning |
|------|---------|
| `npx --yes -p @angular/cli@22.3.0 ng` | Download CLI version 22.3.0 (say yes to the prompt) and run its `ng` command |
| `new tasks-first` | Create a project named `tasks-first` in a new folder of that name |
| `--routing` | Include the router files (lesson 07 uses them) |
| `--style=css` | Plain CSS files for styles (you know CSS from Web 101) |
| `--ssr=false` | No server-side rendering (not needed here) |
| `--skip-git` | Do not start a git repository |
| `--skip-tests` | Do not generate test files (this track does not cover testing) |
| `--ai-config=none` | Do not generate configuration files for AI tools |
| `--package-manager=npm` | Use npm to install the packages |
| `--defaults` | Do not ask questions for options that have a default |

The command downloads packages and takes a few minutes (the cursor may sit still for a while: wait for the final line).

**Questions the CLI can ask, and your answer.** The flags above already answer every question of `ng new`, so you should get **no prompts**. If your terminal still shows one (the wording is typical and differs between CLI versions), answer like this:

| Typical question | Your answer | Why |
|------------------|-------------|-----|
| `Need to install the following packages: @angular/cli@22.3.0 Ok to proceed? (y)` (from `npx`) | `y` and Enter (`--yes` normally answers it for you) | `npx` downloads the CLI for this one command |
| `Would you like to share pseudonymous usage data about this project with the Angular Team...?` | `N` and Enter | The course does not send usage data; `angular.json` below sets `"analytics": false` |
| Which stylesheet format would you like to use? | `CSS` | The course uses plain CSS (`--style=css`) |
| Do you want to enable Server-Side Rendering (SSR) and Static Site Generation (SSG/Prerendering)? | `No` | Not needed (`--ssr=false`) |
| Do you want to create a 'zoneless' application without zone.js? | `Yes` | The course app has no `zone.js` package; all lessons use signals |
| Which AI tools do you want to configure with Angular best practices? | `None` | No AI config files (`--ai-config=none`) |
| What name would you like to use for the new workspace and initial project? | `tasks-first` | The folder and project name used in every lesson |

If you pressed a wrong answer, delete the `tasks-first` folder (`Remove-Item -Recurse -Force tasks-first` in Windows PowerShell, `rm -rf tasks-first` on macOS and Linux) and run the command again. If the command fails with `getaddrinfo ENOTFOUND` or `ETIMEDOUT`, the computer cannot reach the npm registry: check your internet connection or proxy and run the command again.

Expected result (typical; the exact list of files changes between CLI versions):
```text
CREATE tasks-first/README.md
CREATE tasks-first/.editorconfig
CREATE tasks-first/.gitignore
CREATE tasks-first/angular.json
CREATE tasks-first/package.json
CREATE tasks-first/tsconfig.json
CREATE tasks-first/tsconfig.app.json
CREATE tasks-first/public/favicon.ico
CREATE tasks-first/src/index.html
CREATE tasks-first/src/main.ts
CREATE tasks-first/src/styles.css
CREATE tasks-first/src/app/app.config.ts
CREATE tasks-first/src/app/app.routes.ts
CREATE tasks-first/src/app/app.ts
CREATE tasks-first/src/app/app.html
CREATE tasks-first/src/app/app.css
Packages installed successfully.
```

### Step 5. Open the project
**Where: `code101/angular`.** Move into the new folder and open it in VS Code (same commands on every system):
```text
cd tasks-first
code .
```
`code .` opens the current folder in VS Code. Expected: a VS Code window whose Explorer (left side) shows `angular.json`, `package.json`, `src` and more. If the terminal says `code` is not recognised: on Windows, reinstall VS Code and keep **Add to PATH** ticked; on macOS open VS Code, press Cmd+Shift+P, type `Shell Command: Install 'code' command in PATH`, press Enter, then open a new terminal; or on any system use the VS Code menu **File, Open Folder** and choose `tasks-first`.

Open a terminal **inside VS Code**: menu **Terminal, New Terminal**. It starts in `tasks-first`; check with `pwd` (macOS, Linux) or `Get-Location` (Windows). Use this terminal for every command from now on, and open a second one (the `+` button in the terminal panel) when a lesson says "second terminal".

### Step 6. Make your project identical to the course project
The CLI writes some files with slightly different comments or defaults depending on its version. So that everyone has exactly the same project, you now replace a few files with the course versions. **How to replace a file** (used here and in every later lesson): in the VS Code Explorer click the file, press Ctrl+A (macOS: Cmd+A) to select everything, press Delete, paste the content shown below with Ctrl+V (Cmd+V), then save with Ctrl+S (Cmd+S). A dot on the editor tab means "not saved yet". **How to create a file or folder** that does not exist: right-click the parent folder in the Explorer, choose **New File** or **New Folder**, type the name (a name like `greeting/greeting.ts` creates the folder too), press Enter. In every lesson a heading **File: `path`** means "make this file's content exactly as shown", paths are relative to the project folder (`tasks-first`) and use `/` on every system.

**File: `package.json`** (replaces the generated one: it pins every version exactly and removes everything this track does not use)
```json
{
  "name": "tasks-first",
  "version": "1.0.0",
  "private": true,
  "scripts": {
    "ng": "ng",
    "start": "ng serve --host localhost --port 4200",
    "build": "ng build"
  },
  "dependencies": {
    "@angular/common": "22.3.0",
    "@angular/compiler": "22.3.0",
    "@angular/core": "22.3.0",
    "@angular/forms": "22.3.0",
    "@angular/platform-browser": "22.3.0",
    "@angular/router": "22.3.0",
    "rxjs": "7.8.2",
    "tslib": "2.8.1"
  },
  "devDependencies": {
    "@angular/build": "22.3.0",
    "@angular/cli": "22.3.0",
    "@angular/compiler-cli": "22.3.0",
    "typescript": "6.0.3"
  }
}
```

Line by line: `name` is the project name; `private: true` stops an accidental publish to npm; `scripts` are shortcuts you run with `npm run <name>` (`npm start` is a special short form); `dependencies` are packages the **app** needs in the browser; `devDependencies` are tools only needed to build. Exact versions (no `^`) mean everybody installs the same code.

After saving, install again so the packages match. **Where: the `tasks-first` folder, VS Code terminal.** This also creates `package-lock.json`, a file that records the exact version of every package; do not edit it.
```text
npm install --no-audit --no-fund
```
The two flags only hide an audit summary and a funding message. Expected (typical; the number differs): a line such as `added 2xx packages in 40s`, and no red `npm error` lines. If you see `ERESOLVE` or `ETARGET` errors, `package.json` was not pasted exactly: compare it line by line with the block above (every version has no `^` and no `~`).

**File: `angular.json`** (the workspace settings: which file starts the app, which styles and assets to include, what to do for development and production)
```json
{
  "$schema": "./node_modules/@angular/cli/lib/config/schema.json",
  "version": 1,
  "cli": {
    "packageManager": "npm",
    "analytics": false
  },
  "newProjectRoot": "projects",
  "projects": {
    "tasks-first": {
      "projectType": "application",
      "schematics": {
        "@schematics/angular:class": {
          "skipTests": true
        },
        "@schematics/angular:component": {
          "skipTests": true
        },
        "@schematics/angular:directive": {
          "skipTests": true
        },
        "@schematics/angular:guard": {
          "skipTests": true
        },
        "@schematics/angular:interceptor": {
          "skipTests": true
        },
        "@schematics/angular:pipe": {
          "skipTests": true
        },
        "@schematics/angular:resolver": {
          "skipTests": true
        },
        "@schematics/angular:service": {
          "skipTests": true
        }
      },
      "root": "",
      "sourceRoot": "src",
      "prefix": "app",
      "architect": {
        "build": {
          "builder": "@angular/build:application",
          "options": {
            "browser": "src/main.ts",
            "tsConfig": "tsconfig.app.json",
            "assets": [
              {
                "glob": "**/*",
                "input": "public"
              }
            ],
            "styles": [
              "src/styles.css"
            ]
          },
          "configurations": {
            "production": {
              "budgets": [
                {
                  "type": "initial",
                  "maximumWarning": "500kB",
                  "maximumError": "1MB"
                },
                {
                  "type": "anyComponentStyle",
                  "maximumWarning": "4kB",
                  "maximumError": "8kB"
                }
              ],
              "outputHashing": "all"
            },
            "development": {
              "optimization": false,
              "extractLicenses": false,
              "sourceMap": true
            }
          },
          "defaultConfiguration": "production"
        },
        "serve": {
          "builder": "@angular/build:dev-server",
          "configurations": {
            "production": {
              "buildTarget": "tasks-first:build:production"
            },
            "development": {
              "buildTarget": "tasks-first:build:development"
            }
          },
          "defaultConfiguration": "development"
        }
      }
    }
  }
}
```

You do not need to memorise this file. The parts to recognise: `"browser": "src/main.ts"` is where the app starts; `"styles"` lists the global stylesheet; `"assets"` copies everything in `public/` to the site; `skipTests` stops `ng generate` from creating test files; the `production` configuration makes a small, fast build and the `development` configuration keeps it readable for debugging.

**File: `tsconfig.json`** (TypeScript settings for the whole project)
```json
/* To learn more about Typescript configuration file: https://www.typescriptlang.org/docs/handbook/tsconfig-json.html. */
/* To learn more about Angular compiler options: https://angular.dev/reference/configs/angular-compiler-options. */
{
  "compileOnSave": false,
  "compilerOptions": {
    "strict": true,
    "noImplicitOverride": true,
    "noPropertyAccessFromIndexSignature": true,
    "noImplicitReturns": true,
    "noFallthroughCasesInSwitch": true,
    "skipLibCheck": true,
    "isolatedModules": true,
    "experimentalDecorators": true,
    "importHelpers": true,
    "target": "ES2022",
    "module": "preserve"
  },
  "angularCompilerOptions": {
    "enableI18nLegacyMessageIdFormat": false,
    "strictInjectionParameters": true,
    "strictInputAccessModifiers": true,
    "strictTemplates": true
  },
  "files": [],
  "references": [
    {
      "path": "./tsconfig.app.json"
    }
  ]
}
```

`"strict": true` turns on TypeScript's strict checks (the same idea as in Web 101). `strictTemplates` makes the Angular compiler check your HTML templates with the same strictness. The file starts with two comments (`/* ... */`), which this format allows.

**File: `tsconfig.app.json`** (settings for the app code only)
```json
/* To learn more about Typescript configuration file: https://www.typescriptlang.org/docs/handbook/tsconfig-json.html. */
/* To learn more about Angular compiler options: https://angular.dev/reference/configs/angular-compiler-options. */
{
  "extends": "./tsconfig.json",
  "compilerOptions": {
    "types": []
  },
  "include": [
    "src/**/*.ts"
  ],
  "exclude": [
    "src/**/*.spec.ts"
  ]
}
```

If `tsconfig.spec.json` exists in your project it is unused; you can delete it.

### Step 7. Replace the page shell and the icon
The browser loads one HTML file for the whole app, `src/index.html`. Angular fills `<app-root>` with your app.

**File: `src/index.html`**
```html
<!doctype html>
<html lang="en">
<head>
  <meta charset="utf-8">
  <title>Tasks First</title>
  <base href="/">
  <meta name="viewport" content="width=device-width, initial-scale=1">
  <link rel="icon" type="image/svg+xml" href="favicon.svg">
</head>
<body>
  <app-root></app-root>
</body>
</html>
```

`<base href="/">` tells the router that the app lives at the site root. The `<link rel="icon">` line points to an SVG tab icon, so delete the old `public/favicon.ico` (Explorer: right-click it, **Delete**) and create this file (right-click `public`, **New File**, `favicon.svg`):

**File: `public/favicon.svg`** (the CC0 `ui/check-circle` icon from the course art library, drawn in a fixed blue because a browser tab has no text colour to inherit)
```xml
<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 24 24" width="24" height="24" fill="none" stroke="#1d6fb8" stroke-width="2" stroke-linecap="round" stroke-linejoin="round">
  <path d="M22 11.08V12a10 10 0 1 1-5.93-9.14"/><polyline points="22 4 12 14.01 9 11.01"/>
</svg>
```

**File: `src/main.ts`** (the very first TypeScript file that runs; the generated one is normally identical)
```ts
import { bootstrapApplication } from '@angular/platform-browser';
import { appConfig } from './app/app.config';
import { App } from './app/app';

bootstrapApplication(App, appConfig)
  .catch((err) => console.error(err));
```

`bootstrapApplication` starts the app: it takes the root component `App` and the app configuration. `.catch(...)` prints a start-up error to the browser console.

**File: `src/styles.css`** (global styles: they apply to the whole page)
```css
body {
  font-family: system-ui, sans-serif;
  line-height: 1.5;
  margin: 2rem;
}
```

### Step 8. Check the configuration files and write the first component
The router files were generated by `--routing`. Open each of the next two files and make it match what is shown (the generated content is normally the same).

**File: `src/app/app.config.ts`** (app-wide settings, called the **application config**)
```ts
import { ApplicationConfig, provideBrowserGlobalErrorListeners } from '@angular/core';
import { provideRouter } from '@angular/router';

import { routes } from './app.routes';

export const appConfig: ApplicationConfig = {
  providers: [provideBrowserGlobalErrorListeners(), provideRouter(routes)]
};
```

`provideBrowserGlobalErrorListeners()` reports errors that nobody caught; `provideRouter(routes)` switches routing on (lesson 07).

**File: `src/app/app.routes.ts`** (the list of pages; empty until lesson 07)
```ts
import { Routes } from '@angular/router';

export const routes: Routes = [];
```

Now the part you will edit all course long. An Angular app is a tree of **components**: a component is a TypeScript class plus an HTML template plus CSS. `App` is the root component.

**File: `src/app/app.ts`**
```ts
import { Component } from '@angular/core';

@Component({
  selector: 'app-root',
  templateUrl: './app.html',
  styleUrl: './app.css'
})
export class App {
  protected readonly title = 'My first Angular app';
}
```

**File: `src/app/app.html`**
```html
<main class="page">
  <h1>{{ title }}</h1>
  <p>Angular is running. Edit <code>src/app/app.html</code> and save to see this page change.</p>
</main>
```

**File: `src/app/app.css`**
```css
.page {
  max-width: 40rem;
  margin: 0 auto;
}

h1 {
  color: #1d6fb8;
}
```

`{{ title }}` in the HTML is **interpolation**: Angular replaces it with the value of `title` from the class. Lesson 03 explains it fully.

## Run it
Follow these steps in order.
1. **Where: the `tasks-first` folder, VS Code terminal** (check with `pwd` or `Get-Location`). Start the development server:
   ```text
   npm start
   ```
   `npm start` runs the `start` script from `package.json`, which is `ng serve --host localhost --port 4200`. That starts the **development server**: it builds the app in memory, serves it at an address and rebuilds whenever you save a file. The terminal is now busy: leave it open, and do not type new commands in it until the final step.

   **Predict before you look:** which address will you open, and what text will be the page heading?
2. **What you see in the terminal** after 10 to 60 seconds (typical, the timings and file sizes differ):
   ```text
   Application bundle generation complete.
   Watch mode enabled. Watching for file changes...
     Local:   http://localhost:4200/
   ```
   The last line is the address. If instead you see `ERROR` lines, the first one names the file and line to fix; fix it, save, and the server rebuilds by itself.
3. **Check the server from outside the browser (optional).** Open a **second** terminal (VS Code terminal panel, `+` button) in `tasks-first` and run `curl.exe -s http://localhost:4200/` (Windows PowerShell; plain `curl` is a different command there) or `curl -s http://localhost:4200/` (macOS, Linux). Expected: the HTML of `index.html`, containing `<title>Tasks First</title>` and `<app-root></app-root>` (typical: the server also adds a few `<script>` lines).
4. **Open the app.** In your browser open http://localhost:4200/. Expected: the heading "My first Angular app" in blue and the paragraph "Angular is running. Edit src/app/app.html and save to see this page change." below it; the browser tab shows the title "Tasks First" and a blue check-mark icon. Use `localhost`, not `127.0.0.1`: the capstones later depend on that exact name.
5. **Edit and watch it reload.** In VS Code open `src/app/app.html`, change the word "Edit" to "Change" in the paragraph and press Ctrl+S (Cmd+S). In the terminal a new line `Application bundle generation complete.` appears and the browser tab reloads by itself within a second or two; the paragraph now starts with "Change". If nothing happens: the file is not saved (dot on the tab), or you edited a different folder than the one `npm start` runs in.
6. **Stop the server.** Click into the terminal where `npm start` runs and press **Ctrl+C**. Answer `y` if it asks `Terminate batch job (Y/N)?` (it does so only when you use `npm.cmd`). The prompt returns. Reload the browser tab: the page can no longer be reached, which proves the server was the thing serving it.
7. **If port 4200 is busy** (the terminal says `Port 4200 is already in use`): an older `npm start` is still running. Close its terminal or press Ctrl+C in it. To find what holds the port: Windows PowerShell `Get-NetTCPConnection -LocalPort 4200 | Select-Object OwningProcess` then `Get-Process -Id <that number>`; macOS and Linux `lsof -i :4200`. Stop that process (`Stop-Process -Id <number>` or `kill <number>`). Or use another port for this run only: `npm run ng -- serve --host localhost --port 4300` and open http://localhost:4300/.
8. **Make a production build**, the optimised files you would put on a web server. **Where: the `tasks-first` folder**, the same terminal (the server is stopped now):
   ```text
   npm run build
   ```
   Expected output (typical): a table of the generated files with their sizes (a `main-....js` file and a `styles-....css` file) and a line like `Output location: .../tasks-first/dist/tasks-first`. The build fails with a message on any TypeScript or template error, which makes it a good last check. If it reports a size **warning** for a budget, the build still passes; an **error** means a file is too big or wrong.

## How it works
1. `index.html` is the only page. It contains `<app-root>`.
2. `main.ts` calls `bootstrapApplication(App, appConfig)`. Angular finds the component whose `selector` is `app-root` (it is `App`) and renders its template inside the `<app-root>` element.
3. The `@Component` text above the class is a **decorator**: a label that tells Angular "this class is a component, here are its selector, template file and style file".
4. The development server watches your files. When you save, it rebuilds and tells the browser to reload.

**Misconception:** "Angular runs in my terminal." No: `ng serve` only prepares and delivers files. The app itself runs in the browser, like the JavaScript you wrote in Web 101.

**Two TypeScript versions.** Web 101 teaches TypeScript 7.0.2. Angular 22 only accepts TypeScript 6.0.x, so this project pins 6.0.3. The language you learned is the same; only the compiler inside the project differs.

## Try it
Apply the starter file `exercise/starter/src/app/app.html` with the [starter recipe](../../README.md#apply-an-exercise-starter) (it overwrites your `src/app/app.html`; if you prefer, open the starter in the download and copy its text into your file by hand), then:
1. **Guided:** complete the three TODO comments in `app.html`: an `<h2>`, a paragraph and a list of three items.
2. **Change:** in `app.ts` change the value of `title`, and in `app.css` change the heading colour. Predict what you will see before you save.
3. **Stretch (optional):** add a `<footer>` with your name. There is no single right answer: where on the page does it read best?

<details><summary>Solution for rung 1</summary>

**File: `exercise/solution/src/app/app.html`**
```html
<main class="page">
  <h1>{{ title }}</h1>
  <p>Angular is running. Edit <code>src/app/app.html</code> and save to see this page change.</p>
  <h2>About me</h2>
  <p>I am learning Angular to build web apps that talk to a real server.</p>
  <ul>
    <li>A task list</li>
    <li>A small team dashboard</li>
    <li>A form that checks its own input</li>
  </ul>
</main>
```

</details>

## Check yourself
1. What is the difference between Node and npm? <details><summary>Answer</summary>Node runs JavaScript programs and tools outside the browser; npm downloads the packages those programs use.</details>
2. Why do we run the CLI with `npx -p @angular/cli@22.3.0 ng` instead of installing it globally? <details><summary>Answer</summary>It pins one exact version per project and leaves nothing installed on the computer.</details>
3. Which file contains `<app-root>` and which file decides which component fills it? <details><summary>Answer</summary>`src/index.html` contains the element; `src/main.ts` passes `App` (whose selector is `app-root`) to `bootstrapApplication`.</details>
4. You change `title` in `app.ts` but the page does not change. Name two likely reasons. <details><summary>Answer</summary>The file is not saved (dot on the tab) or the development server is not running (or shows a build error in the terminal).</details>

## Common mistakes
| Symptom or error text | Cause | Fix |
|---|---|---|
| `ng` is not recognized (Windows) or `ng: command not found` | The CLI is not installed globally (on purpose) | Use `npx --yes -p @angular/cli@22.3.0 ng ...`, or inside the project `npm run ng -- <command>` |
| `npm.ps1 cannot be loaded because running scripts is disabled on this system` | PowerShell's script policy | Run `Set-ExecutionPolicy -Scope CurrentUser -ExecutionPolicy RemoteSigned` once (Step 2), or use `npm.cmd` and `npx.cmd` |
| Typical message: the serve command "requires to be run in an Angular project, but a project definition could not be found" | The terminal is not inside `tasks-first` | `cd` into the folder that contains `angular.json` |
| Typical message: npm cannot find `package.json` (`ENOENT`) | Wrong folder for an `npm` command | `cd tasks-first` first |
| The page shows `{{ title }}` as text or a blank page | `app.html` or `app.ts` was not saved, or the browser console shows an error | Save both files, read the terminal and the browser console (F12) |
| Typical message: port 4200 is already in use | An older `npm start` is still running | Run Run-it step 7 (find and stop it, or use port 4300) |

## Best practice
Pin versions and run the CLI through the project: the same command then does the same thing for everybody, today and in a year. Source: Angular, Setting up the local environment https://angular.dev/tools/cli/setup-local

## Going further
- Read the version table at https://angular.dev/reference/versions to see which Node and TypeScript each Angular version needs.
- The full list of `ng new` options: https://angular.dev/cli/new

## Summary
- You installed (or checked) Node and npm and read their versions.
- You created an Angular project with `npx` and the CLI, and replaced the configuration with the course versions.
- You started the development server, saw the page at http://localhost:4200/ and watched an edit appear.
- You built the app once for production.

## Next lesson
02. Project tour and standalone components: what every file does, and how to make your own component.

<details>
<summary>Files that did not change in this lesson (listed so this page is complete)</summary>

**File: `.gitignore`**

```
node_modules/
dist/
.angular/
.env
*.log
```

</details>

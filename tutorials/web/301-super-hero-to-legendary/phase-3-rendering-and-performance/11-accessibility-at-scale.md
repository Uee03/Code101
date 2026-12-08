---
track: web
level: 301
phase: 3
phase_name: rendering-and-performance
lesson: "11"
title: "Accessibility at scale: focus, announcements, dialogs and audits"
time: "Angular track 90 to 110 min; React track 70 to 85 min; following both about 3 hours"
prerequisites: [web-201.09, web-301.04, angular-201.09, react-201.09]
versions: { node: "26.13.1", npm: "11.20.0", angular: "22.3.0", "typescript (Angular)": "6.0.3", rxjs: "7.8.2", axe-core: "4.14.1", react: "19.3.1", vite: "8.3.8", "typescript (React)": "5.9.3", eslint: "9.39.5", eslint-plugin-jsx-a11y: "6.10.2" }
verified: 2026-12-07 on Windows 11, Node 26.13.1
source: source/web/301-super-hero-to-legendary/phase-3-rendering-and-performance/11-accessibility-at-scale/
assets: []
---

# 11. Accessibility at scale: focus, announcements, dialogs and audits


## What you will be able to do
By the end of this lesson you will be able to:
- explain why accessibility must be built once, in shared code, and checked in layers
- manage focus after every change that removes or replaces the focused element, and announce outcomes through a live region
- Angular: build a dialog on the native `<dialog>` element and move focus after each route change. React: catch accessibility mistakes with lint, a development-only axe audit and a manual checklist
- say what automated tools cannot judge, and set up an audit process around them

## Recap
1. In lesson 04 the token pipeline checked contrast per theme. Which ratio does normal text need? <details><summary>Answer</summary>4.5:1 (WCAG 1.4.3); large text and component boundaries need 3:1.</details>
2. In your 201 accessibility lesson: why must a live region exist before its message changes? <details><summary>Answer</summary>Assistive technology watches a region it already knows; a region inserted together with its text is often not announced.</details>

## Why it matters
Accessibility fails quietly. One developer adds a `div` with a click handler; nobody notices because a mouse still works. Over a year, forty such changes make the product unusable by keyboard. Think of a building: a ramp added by every shop owner in their own way produces ten different slopes, and some are too steep. Accessibility is a property of the whole system, so at scale you build the behaviour **once**, in shared components and providers, give it checks, and make the right way the easy way. The question is not "do we know the rules" but "what stops the forty-first mistake". The answer is layers: types and lint catch patterns while typing, a runtime audit catches what only exists in the rendered page, and people check what no tool can ("does this make sense with a screen reader?").

It is also a legal and commercial matter in many markets. This lesson does not give legal advice; it gives engineering practice.

## What you will build
| | Angular track | React track |
|---|---|---|
| Project | `a11y-lab`: a two-page app (Tasks, About) | `a11y-lab`: a task panel with a labelled form and remove buttons |
| Focus | `provideRouteFocus()`: after every navigation except the first, focus moves to the page `h1` | focus moves to the heading after a deletion |
| Announcements | `Announcer` with two live regions (polite and assertive) created at start-up | a live-region `Announcer` rendered at start-up |
| Dialog | `DsDialog`, built on the native `<dialog>` element | not part of this track (the ADR compares options) |
| Checks | a development-only axe-core audit panel | ESLint `jsx-a11y` plus a development-only axe audit one second after the page stops changing |
| Page basics | skip link, sticky header that does not hide focus, 44-pixel targets, visible focus, reduced motion | skip link, landmarks, reduced motion and forced colours |

## Before you start
- Follow **one** track, **Angular** or **React**; the other is there to compare. Do the steps of your track, then continue at "How it works".
- Prerequisite lessons: Web 301 lesson 04 (design tokens) and the 201 accessibility lesson of your framework (see the front matter).
- Source pack (optional): every file is shown in full in this lesson, so you can follow without it. The finished code, the exercise starter and the solution are in the
  course repository https://github.com/Uee03/Code101 under `source/web/301-super-hero-to-legendary/phase-3-rendering-and-performance/11-accessibility-at-scale/` (folders `code/angular` and `code/react`; on that page choose **Code, Download ZIP**, or run
  `git clone https://github.com/Uee03/Code101.git`).
- No `package-lock.json` is supplied: `npm install` creates it.

### What to install
Node.js install steps per operating system are in Web 101 lesson 01, [section What to install](../../101-zero-to-hero/phase-1-html-and-css/01-first-html-page.md#what-to-install). Angular, React, Vite, ESLint and `axe-core` are installed **inside each project** by `npm install`, never globally; the Angular CLI runs through the project's own `npm` scripts.

| Tool | Version | Why you need it | Install | Check (expected output) |
|---|---|---|---|---|
| Node.js with npm | Node 26.13.1, npm 11.20.0 | Runs the CLI, Vite and ESLint | Windows: `winget install --id OpenJS.NodeJS.LTS --version 26.13.1 -e`; macOS and Linux: [nodejs.org/en/download/archive/v26.13.1](https://nodejs.org/en/download/archive/v26.13.1) | `node --version` prints `v26.13.1`; `npm --version` prints `11.20.0` |
| Chrome or Edge | a current release | DevTools Console (the React audit prints there) and keyboard testing | [google.com/chrome](https://www.google.com/chrome/); Edge is preinstalled on Windows | `chrome://version` or `edge://version` shows a version number |
| A keyboard | any | Every check in this lesson is done with Tab, Shift+Tab, Enter, Space and Escape | none | none |
| A screen reader (optional, recommended) | NVDA current, VoiceOver or Narrator | Hear what the live regions and focus changes say | Windows: [NVDA](https://www.nvaccess.org/download/) (free) or Narrator (built in, toggle with Windows+Ctrl+Enter); macOS: VoiceOver (built in, toggle with Command+F5) | It speaks the name of the focused element when you press Tab |

If you have no screen reader, do the keyboard steps and read the "Measurements to take" section. Commands are the same on Windows PowerShell, macOS and Linux unless the text gives separate forms. On Windows, if `npm.ps1 cannot be loaded`, write `npm.cmd` and `npx.cmd`.

**Ports used.** 4200 (Angular `npm start`), 5173 (Vite, `strictPort`, so it fails instead of choosing another port) and 4173 (`vite preview`). If a port is busy: Windows PowerShell `netstat -ano | findstr :4200` then `Stop-Process -Id <PID>` (last number of the line); macOS and Linux `lsof -i :4200` then `kill <PID>`. Stop any server with **Ctrl+C** in its terminal.

## Follow the Angular track
Skip this part if you follow React.

### Angular step 1. Create the folders
Open PowerShell (Windows) or a terminal (macOS/Linux); the starting folder does not matter.

**Windows PowerShell**
```powershell
$root = "$HOME/code101/web301/lesson11-angular"
New-Item -ItemType Directory -Force -Path "$root/src/app/a11y", "$root/src/app/pages", "$root/src/app/dev" | Out-Null
Set-Location $root
```

**macOS/Linux**
```bash
mkdir -p "$HOME/code101/web301/lesson11-angular"/src/app/{a11y,pages,dev}
cd "$HOME/code101/web301/lesson11-angular"
```
Expected result: no output, and the prompt ends in `lesson11-angular`. Open this folder alone in your editor (VS Code: `code .`) and create every file below there (Explorer **New File**, type the path, paste the listing, save with Ctrl+S or macOS Command+S). All later commands run in this folder.

### Angular step 2. Configuration
**File: `package.json`**
```json
{
  "name": "a11y-lab",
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
    "@angular/platform-browser": "22.3.0",
    "@angular/router": "22.3.0",
    "rxjs": "7.8.2",
    "tslib": "2.8.1"
  },
  "devDependencies": {
    "@angular/build": "22.3.0",
    "@angular/cli": "22.3.0",
    "@angular/compiler-cli": "22.3.0",
    "axe-core": "4.14.1",
    "typescript": "6.0.3"
  }
}
```
`axe-core` is a **dev** dependency: it is the engine of the Deque axe accessibility checker. It is imported only from a development panel, loaded lazily.

**File: `src/index.html`**
```html
<!doctype html>
<html lang="en">
<head>
  <meta charset="utf-8">
  <title>Accessibility lab</title>
  <base href="/">
  <meta name="viewport" content="width=device-width, initial-scale=1">
  <link rel="icon" href="data:,">
</head>
<body>
  <app-root></app-root>
</body>
</html>
```
The page language (`lang="en"`) and a meaningful `<title>` are the first two things a screen reader reads. WCAG 3.1.1 (Language of Page) and 2.4.2 (Page Titled).

**File: `angular.json`**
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
    "tasks-app": {
      "projectType": "application",
      "root": "",
      "sourceRoot": "src",
      "prefix": "app",
      "architect": {
        "build": {
          "builder": "@angular/build:application",
          "options": {
            "browser": "src/main.ts",
            "tsConfig": "tsconfig.app.json",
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
              "buildTarget": "tasks-app:build:production"
            },
            "development": {
              "buildTarget": "tasks-app:build:development"
            }
          },
          "defaultConfiguration": "development"
        }
      }
    }
  }
}
```
The Angular CLI project file. Key points: `browser` is the entry file; `tsConfig` is the compiler configuration used by the build; `budgets` fail or warn the production build when the initial bundle or one component's styles grow past the limits (placeholders, as in lesson 09); `defaultConfiguration` makes `npm run build` a production build and `npm start` a development build (`serve`). The project name `tasks-app` appears in `buildTarget`. There is no `polyfills` entry and no `zone.js`: Angular 22 apps are zoneless.

**File: `tsconfig.json`**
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
Strict TypeScript and strict template checking for the whole project; it compiles nothing itself and points to `tsconfig.app.json`.

**File: `tsconfig.app.json`**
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
The configuration the build uses: it extends `tsconfig.json`, loads no global type packages and compiles every `.ts` file under `src` except tests.

**File: `.gitignore`**
```
node_modules/
dist/
.angular/
.env
*.log
```
What Git must not commit: installed packages, build output, the Angular cache, local environment files and logs.

**File: `src/main.ts`**
```ts
import { bootstrapApplication } from '@angular/platform-browser';
import { appConfig } from './app/app.config';
import { App } from './app/app';

bootstrapApplication(App, appConfig)
  .catch((err) => console.error(err));
```
The browser entry point: starts the root component `App` with the configuration from `src/app/app.config.ts` (step 7).

Install, in the project folder (all files above saved):
```bash
npm install --no-audit --no-fund
```
Expected result: after a minute or so a line like `added 300 packages in 40s` (typical; the number varies), a `node_modules` folder and a `package-lock.json`. If you see `ENOENT ... package.json`, your terminal is not in `lesson11-angular`.

### Angular step 3. Global styles: the cheap accessibility wins
**File: `src/styles.css`**
```css
:root {
  color-scheme: light dark;
  font-family: system-ui, sans-serif;
}

html {
  /* A sticky header must not hide the element that has focus (WCAG 2.4.11): keep room above anything scrolled into view. */
  scroll-padding-top: 4.5rem;
}

body {
  margin: 0;
  line-height: 1.5;
}

header {
  position: sticky;
  inset-block-start: 0;
  padding: 0.5rem 1rem;
  background: Canvas;
  border-block-end: 1px solid CanvasText;
}

main {
  padding: 1rem;
}

nav a {
  display: inline-flex;
  align-items: center;
  min-block-size: 2.75rem;
  padding-inline: 0.5rem;
}

button {
  min-block-size: 2.75rem;
  min-inline-size: 2.75rem;
}

:focus-visible {
  outline: 3px solid Highlight;
  outline-offset: 2px;
}

.skip-link {
  position: absolute;
  inset-inline-start: 0.5rem;
  inset-block-start: -5rem;
  padding: 0.5rem 1rem;
  background: Canvas;
  border: 2px solid CanvasText;
  z-index: 1;
}

.skip-link:focus {
  inset-block-start: 0.5rem;
}

.visually-hidden {
  position: absolute;
  inline-size: 1px;
  block-size: 1px;
  margin: -1px;
  padding: 0;
  overflow: hidden;
  clip-path: inset(50%);
  white-space: nowrap;
  border: 0;
}

@media (prefers-reduced-motion: reduce) {
  *,
  ::before,
  ::after {
    animation-duration: 0.01ms !important;
    transition-duration: 0.01ms !important;
    scroll-behavior: auto !important;
  }
}
```
Rule by rule:
- `scroll-padding-top`: when the browser scrolls a focused element into view, it leaves this space above it, so the **sticky** header cannot cover it (WCAG 2.2, 2.4.11 Focus Not Obscured, level AA).
- `nav a` and `button` get a minimum 44 CSS pixel box (2.75 rem at the default size). WCAG 2.2 requires at least 24 by 24 (2.5.8 Target Size Minimum, AA); 44 is the usual comfortable touch size.
- `:focus-visible` draws a 3 pixel outline using the system `Highlight` colour, only when the browser decides focus should be visible (keyboard use). Never write `outline: none` without a replacement.
- `.skip-link` is placed off-screen and moves on-screen when it receives focus; the first Tab press reveals it (WCAG 2.4.1 Bypass Blocks). `z-index: 1` keeps it above the sticky header, which comes later in the page and would otherwise paint over it.
- `.visually-hidden` hides text visually but keeps it for screen readers (the standard "clip" technique; `display: none` would hide it from them too).
- The `prefers-reduced-motion` block reduces animations for users who asked their system for it (2.3.3 is AAA; honouring the setting is still the right default).

### Angular step 4. The shared accessibility toolbox
**File: `src/app/a11y/announcer.ts`**
```ts
import { DOCUMENT, Injectable, inject } from '@angular/core';

export type Politeness = 'polite' | 'assertive';

// One live region per politeness level, created at start-up and kept in the page for the life of the app.
// A region must already exist when its text changes, otherwise some screen readers say nothing.
@Injectable({ providedIn: 'root' })
export class Announcer {
  private readonly document = inject(DOCUMENT);
  private readonly regions: Record<Politeness, HTMLElement> = {
    polite: this.createRegion('polite'),
    assertive: this.createRegion('assertive')
  };

  announce(message: string, politeness: Politeness = 'polite'): void {
    const region = this.regions[politeness];
    // Clearing first makes a repeated message count as a change, so it is read again.
    region.textContent = '';
    setTimeout(() => {
      region.textContent = message;
    }, 50);
  }

  private createRegion(politeness: Politeness): HTMLElement {
    const region = this.document.createElement('div');
    region.setAttribute('aria-live', politeness);
    region.setAttribute('aria-atomic', 'true');
    region.className = 'visually-hidden';
    this.document.body.appendChild(region);
    return region;
  }
}
```
`polite` waits until the screen reader is idle; `assertive` interrupts and is for errors that need immediate attention. **Most messages should be polite.** `aria-atomic="true"` makes the whole region be read, not only the changed part. The service is created the first time something injects it; inject it early (for example from the root component) if you need the region to exist from the start.

**File: `src/app/a11y/dialog.ts`**
```ts
import { ChangeDetectionStrategy, Component, ElementRef, input, output, viewChild } from '@angular/core';

let nextId = 0;

// Built on the native <dialog>: the browser provides the focus trap, Escape, the backdrop and the return of focus.
@Component({
  selector: 'ds-dialog',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <dialog #dialog [attr.aria-labelledby]="titleId" (close)="closed.emit()">
      <header>
        <h2 [id]="titleId">{{ heading() }}</h2>
        <button type="button" (click)="close()">Close</button>
      </header>
      <ng-content />
    </dialog>
  `,
  styles: `
    dialog {
      inline-size: min(32rem, 90vw);
      padding: 1rem;
      border: 2px solid CanvasText;
      border-radius: 0.5rem;
    }

    dialog::backdrop {
      background: rgb(0 0 0 / 0.5);
    }

    header {
      position: static;
      display: flex;
      align-items: center;
      justify-content: space-between;
      padding: 0;
      border: 0;
    }

    h2 {
      margin: 0;
      font-size: 1.25rem;
    }
  `
})
export class DsDialog {
  readonly heading = input.required<string>();
  readonly closed = output<void>();

  protected readonly titleId = `ds-dialog-title-${nextId++}`;
  private readonly dialog = viewChild.required<ElementRef<HTMLDialogElement>>('dialog');

  open(): void {
    const element = this.dialog().nativeElement;
    if (!element.open) {
      element.showModal();
    }
  }

  close(): void {
    this.dialog().nativeElement.close();
  }
}
```
Why the native `<dialog>` and `showModal()`: the browser makes the rest of the page inert, traps Tab inside the dialog, closes it on Escape, draws the backdrop and (per the HTML specification) returns focus to the previously focused element when it closes. Re-implementing that with `div`s and `aria-modal` is where most accessibility bugs in custom dialogs come from. `aria-labelledby` ties the dialog's name to its heading. `closed` re-emits the native `close` event, which fires however the dialog was closed (button, Escape, form). The module-level `nextId` counter is fine in the browser; with SSR (lesson 10) a counter shared across requests would produce different ids on server and browser, so prefer a framework-provided id there.

**File: `src/app/a11y/route-focus.ts`**
```ts
import { DOCUMENT, DestroyRef, EnvironmentProviders, Injector, afterNextRender, inject, provideAppInitializer } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { NavigationEnd, Router } from '@angular/router';
import { filter, skip } from 'rxjs';

// After every navigation except the first, move focus to the page heading. Done once for the whole app,
// so no page can forget it and no page does it differently.
export function provideRouteFocus(): EnvironmentProviders {
  return provideAppInitializer(() => {
    const router = inject(Router);
    const doc = inject(DOCUMENT);
    const injector = inject(Injector);

    router.events
      .pipe(
        filter((event): event is NavigationEnd => event instanceof NavigationEnd),
        skip(1),
        takeUntilDestroyed(inject(DestroyRef))
      )
      .subscribe(() => {
        afterNextRender(
          () => {
            const heading = doc.querySelector<HTMLElement>('main h1');
            if (heading) {
              heading.tabIndex = -1;
              heading.focus({ preventScroll: true });
            }
          },
          { injector }
        );
      });
  });
}
```
- `provideAppInitializer` runs once when the app starts, in an injection context.
- `skip(1)` ignores the first `NavigationEnd` (the initial page load): stealing focus on first load would skip the skip link and surprise users.
- `afterNextRender` waits until the **new** page has been drawn, then looks for `main h1`. Focusing the heading makes a screen reader read it, which announces the new page.
- `tabIndex = -1` lets a non-interactive element receive programmatic focus without joining the Tab order.
- A convention is now enforced: **every routed page must have exactly one `h1` inside `main`.**

### Angular step 5. Pages
**File: `src/app/pages/tasks.ts`**
```ts
import { ChangeDetectionStrategy, Component, ElementRef, Injector, afterNextRender, inject, signal, viewChild } from '@angular/core';
import { Announcer } from '../a11y/announcer';
import { DsDialog } from '../a11y/dialog';

interface Task {
  readonly id: number;
  readonly title: string;
}

@Component({
  selector: 'app-tasks',
  imports: [DsDialog],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <h1 #title tabindex="-1">Tasks</h1>
    <p>{{ tasks().length }} tasks</p>
    <ul>
      @for (task of tasks(); track task.id) {
        <li>
          {{ task.title }}
          <button type="button" (click)="ask(task, confirm)">
            Delete<span class="visually-hidden"> {{ task.title }}</span>
          </button>
        </li>
      } @empty {
        <li>Nothing left to do.</li>
      }
    </ul>

    <ds-dialog #confirm heading="Delete this task?" (closed)="pending.set(null)">
      <p>"{{ pending()?.title }}" will be removed.</p>
      <button type="button" autofocus (click)="confirm.close()">Cancel</button>
      <button type="button" (click)="remove(confirm)">Delete</button>
    </ds-dialog>
  `
})
export class Tasks {
  private readonly announcer = inject(Announcer);
  private readonly injector = inject(Injector);
  private readonly title = viewChild.required<ElementRef<HTMLElement>>('title');

  protected readonly tasks = signal<Task[]>([
    { id: 1, title: 'Write the OpenAPI file' },
    { id: 2, title: 'Seed the database' },
    { id: 3, title: 'Build the board' }
  ]);
  protected readonly pending = signal<Task | null>(null);

  protected ask(task: Task, dialog: DsDialog): void {
    this.pending.set(task);
    dialog.open();
  }

  protected remove(dialog: DsDialog): void {
    const task = this.pending();
    if (!task) {
      return;
    }
    dialog.close();
    this.tasks.update((list) => list.filter((candidate) => candidate.id !== task.id));
    this.announcer.announce(`Deleted ${task.title}`);
    // The button that opened the dialog is gone, so the browser has nowhere to return focus to: put it somewhere meaningful.
    afterNextRender(() => this.title().nativeElement.focus(), { injector: this.injector });
  }
}
```
Four accessibility decisions in one component:
1. **Accessible names for repeated buttons.** Three buttons all reading "Delete" are indistinguishable in a list of buttons. The visually hidden span makes them "Delete Write the OpenAPI file" and so on.
2. **`autofocus` on Cancel.** For a destructive confirmation, focus starts on the safe choice. `showModal()` honours `autofocus` inside the dialog.
3. **Focus after removal.** The browser returns focus to the opener, but the opener was removed, so we focus the heading explicitly. Rule: if the focused element can disappear, decide where focus goes **before** you remove it.
4. **Announce the outcome** ("Deleted ...") so a screen reader user knows the action worked, without moving focus.

**File: `src/app/pages/about.ts`**
```ts
import { ChangeDetectionStrategy, Component } from '@angular/core';

@Component({
  selector: 'app-about',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <h1>About</h1>
    <p>This page exists to show that focus moves to the heading after a navigation.</p>
  `
})
export class About {}
```

### Angular step 6. The audit helper (development only)
**File: `src/app/dev/audit.ts`**
```ts
export interface AuditFinding {
  readonly id: string;
  readonly impact: string | null | undefined;
  readonly help: string;
  readonly nodes: number;
}

// Development only: axe-core finds a subset of accessibility problems automatically. A clean run is not a pass.
export async function runAxeAudit(root: Element): Promise<AuditFinding[]> {
  const { default: axe } = await import('axe-core');
  const results = await axe.run(root, {
    runOnly: { type: 'tag', values: ['wcag2a', 'wcag2aa', 'wcag21a', 'wcag21aa', 'wcag22aa'] }
  });
  return results.violations.map((violation) => ({
    id: violation.id,
    impact: violation.impact,
    help: violation.help,
    nodes: violation.nodes.length
  }));
}
```
`axe.run(context, options)` checks the page (or one element) against rules; `runOnly` with tags restricts it to WCAG 2.0, 2.1 and 2.2 level A and AA rules. A **violation** is a definite failure; axe also reports "incomplete" results that need a human, which this helper ignores.

**File: `src/app/dev/audit-panel.ts`**
```ts
import { ChangeDetectionStrategy, Component, signal } from '@angular/core';
import { AuditFinding } from './audit';

@Component({
  selector: 'app-audit-panel',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <section aria-labelledby="audit-heading">
      <h2 id="audit-heading">Developer audit (axe-core, development builds only)</h2>
      <button type="button" (click)="run()">Run audit</button>
      @if (findings(); as list) {
        <p>{{ list.length }} rule(s) with violations.</p>
        <ul>
          @for (finding of list; track finding.id) {
            <li>{{ finding.id }} ({{ finding.impact }}): {{ finding.help }}, {{ finding.nodes }} element(s)</li>
          }
        </ul>
      }
    </section>
  `
})
export class AuditPanel {
  protected readonly findings = signal<AuditFinding[] | null>(null);

  protected async run(): Promise<void> {
    const { runAxeAudit } = await import('./audit');
    this.findings.set(await runAxeAudit(document.body));
  }
}
```
The `AuditFinding` import is only a type, so the compiler removes it; `./audit` and `axe-core` are loaded by the dynamic `import()` only when the button is pressed.

### Angular step 7. The shell
**File: `src/app/app.ts`**
```ts
import { ChangeDetectionStrategy, Component, isDevMode } from '@angular/core';
import { RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { AuditPanel } from './dev/audit-panel';

@Component({
  selector: 'app-root',
  imports: [RouterLink, RouterLinkActive, RouterOutlet, AuditPanel],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './app.html'
})
export class App {
  protected readonly dev = isDevMode();

  // A plain href="#main" would go to the <base href> address, so the skip link moves focus itself.
  protected skip(event: Event): void {
    event.preventDefault();
    document.getElementById('main')?.focus();
  }
}
```

**File: `src/app/app.html`**
```html
<a class="skip-link" href="#main" (click)="skip($event)">Skip to main content</a>
<header>
  <nav aria-label="Main">
    <a routerLink="/" routerLinkActive="active" ariaCurrentWhenActive="page" [routerLinkActiveOptions]="{ exact: true }">Tasks</a>
    <a routerLink="/about" routerLinkActive="active" ariaCurrentWhenActive="page">About</a>
  </nav>
</header>
<main id="main" tabindex="-1">
  <router-outlet />
  @if (dev) {
    <app-audit-panel />
  }
</main>
```
`isDevMode()` is true under `ng serve` and false in a production build, so the panel does not appear for users.

**File: `src/app/app.routes.ts`**
```ts
import { Routes } from '@angular/router';

export const routes: Routes = [
  {
    path: '',
    title: 'Tasks',
    loadComponent: () => import('./pages/tasks').then((m) => m.Tasks)
  },
  {
    path: 'about',
    title: 'About',
    loadComponent: () => import('./pages/about').then((m) => m.About)
  }
];
```
Each route has a `title`: Angular sets `document.title` after navigation, which gives a screen reader user the page name (2.4.2).

**File: `src/app/app.config.ts`**
```ts
import { ApplicationConfig, provideBrowserGlobalErrorListeners } from '@angular/core';
import { provideRouter } from '@angular/router';
import { provideRouteFocus } from './a11y/route-focus';
import { routes } from './app.routes';

export const appConfig: ApplicationConfig = {
  providers: [provideBrowserGlobalErrorListeners(), provideRouter(routes), provideRouteFocus()]
};
```

### Run it (Angular)
In the project folder:
```bash
npm start
```
Expected output: Angular prints `Application bundle generation complete.` and `Local: http://localhost:4200/` (typical wording). Open http://localhost:4200/ in Chrome or Edge. If the port is busy, see "Ports used" in Before you start.

**Predict first** (write down your answers):
1. You press Tab once on a fresh page load. What gets focus, and what do you see?
2. On the Tasks page you delete the second task through the dialog with the keyboard only. Where is focus afterwards?
3. You press the About link with Enter. Where is focus afterwards, and why is it **not** there on the very first page load?

Expected behaviour (derived from the code and the HTML specification; not seen in a browser):
1. The skip link slides into view at the top left ("Skip to main content") with a 2 pixel border and the focus outline. Pressing Enter moves focus to the `main` region (it has `tabindex="-1"`), so the next Tab press goes to the first control inside the page, not back through the navigation.
2. After Tab to a Delete button and Enter, the modal dialog opens, the rest of the page is inert, and focus is on **Cancel**. Tab cycles Cancel, Delete and Close (and wraps); Escape closes the dialog. Choosing Delete closes it, removes the task, the status line changes to "2 tasks", a screen reader says "Deleted Seed the database" (live region), and focus is on the "Tasks" heading.
3. Focus is on the "About" heading (the router finished navigating and `provideRouteFocus` ran after the next render). On the first load it is not moved because `skip(1)` ignores the first navigation: otherwise the skip link would never be reachable.

Try the audit: scroll to the bottom and press **Run audit**. Expected (not run): a count such as "N rule(s) with violations." and a list; because the markup of this lab was written to pass, a clean result ("0 rule(s) with violations.") is the likely outcome, but do not take that as proof of accessibility (see below). Then break something on purpose: in `tasks.ts` remove the `visually-hidden` span from the Delete button and run the audit again. The buttons are then all named "Delete", which is still a valid accessible name, so axe has nothing to report: a real accessibility problem that automation does not catch. To see a violation, make one button empty (`<button type="button"></button>`) and run again; the rule `button-name` should report it.

Production build (stop the dev server with Ctrl+C first, then in the same folder):
```bash
npm run build
```
Expected: a successful build; `AuditPanel` is part of the code but never rendered, and `axe-core` sits in a lazy chunk that is never requested because `dev` is false.

## Follow the React track
Skip this part if you follow Angular. Tests are not part of this track; lint and the browser audit are the checks.

### React step 1. The layers
```mermaid
flowchart LR
    A["Types<br/>(required label)"] --> B["Lint<br/>(jsx-a11y, on every save and in CI)"]
    B --> C["Runtime audit<br/>(axe-core in dev)"]
    C --> D["Manual checks<br/>(keyboard, zoom, screen reader)"]
    D --> E["Real users<br/>(feedback channel)"]
```
| Layer | Catches | Misses |
|---|---|---|
| Types | A missing name on your own components | Anything not modelled in a prop |
| Lint | A `div` with `onClick`, a `label` not tied to an input, an `img` without `alt` | What depends on runtime data or computed CSS (contrast, focus order) |
| axe-core in the page | Contrast, duplicate ids, wrong ARIA, names that are empty at run time | Whether the experience makes sense, keyboard flows, reading order sense |
| Manual checks | Flow and meaning | Regressions between checks |

### React step 2. Folders and project files
Open PowerShell (Windows) or a terminal (macOS/Linux); the starting folder does not matter.

**Windows PowerShell**
```powershell
New-Item -ItemType Directory -Force "$HOME/code101/web301/lesson11-react/src/a11y"
Set-Location "$HOME/code101/web301/lesson11-react"
```
**macOS/Linux**
```bash
mkdir -p "$HOME/code101/web301/lesson11-react/src/a11y"
cd "$HOME/code101/web301/lesson11-react"
```
Expected result: the prompt ends in `lesson11-react`. Open this folder alone in your editor (VS Code: `code .`) and create every file below there (Explorer **New File**, type the path, paste, save with Ctrl+S or macOS Command+S). All later commands run in this folder.

**File: `package.json`**
```json
{
  "name": "a11y-lab",
  "private": true,
  "version": "1.0.0",
  "type": "module",
  "scripts": {
    "dev": "vite",
    "build": "tsc -b && vite build",
    "lint": "eslint src",
    "preview": "vite preview"
  },
  "dependencies": {
    "react": "19.3.1",
    "react-dom": "19.3.1"
  },
  "devDependencies": {
    "@eslint/js": "9.39.5",
    "@types/node": "26.6.6",
    "@types/react": "19.3.0",
    "@types/react-dom": "19.3.0",
    "@vitejs/plugin-react": "6.3.0",
    "axe-core": "4.14.1",
    "eslint": "9.39.5",
    "eslint-plugin-jsx-a11y": "6.10.2",
    "eslint-plugin-react-hooks": "7.1.1",
    "globals": "17.14.0",
    "typescript": "5.9.3",
    "typescript-eslint": "8.74.0",
    "vite": "8.3.8"
  }
}
```
`axe-core` is a development dependency: it is only used in development and must not reach users.

**File: `.gitignore`**
```text
node_modules
dist
.env
*.log
*.tsbuildinfo
```
What Git must not commit: installed packages, build output, local environment files, logs and TypeScript build caches.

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
This root file compiles nothing itself; it points at the two real configurations below (`tsc -b` builds both).

**File: `tsconfig.app.json`**
```json
{
  "compilerOptions": {
    "target": "ES2022",
    "lib": ["ES2022", "DOM", "DOM.Iterable"],
    "module": "ESNext",
    "moduleResolution": "Bundler",
    "allowImportingTsExtensions": true,
    "resolveJsonModule": true,
    "isolatedModules": true,
    "verbatimModuleSyntax": true,
    "noEmit": true,
    "strict": true,
    "noUncheckedIndexedAccess": true,
    "skipLibCheck": true,
    "jsx": "react-jsx",
    "types": ["vite/client"],
    "paths": { "@/*": ["./src/*"] },
    "tsBuildInfoFile": "./node_modules/.tmp/tsconfig.app.tsbuildinfo"
  },
  "include": ["src"]
}
```
Type-checks the browser code in `src` (`DOM` library, `react-jsx` for JSX, Vite's types); `noEmit` because Vite produces the output, `tsc` only checks. The `paths` entry is unused in this lesson.

**File: `tsconfig.node.json`**
```json
{
  "compilerOptions": {
    "target": "ES2022",
    "lib": ["ES2022", "DOM", "DOM.Iterable"],
    "module": "ESNext",
    "moduleResolution": "Bundler",
    "allowImportingTsExtensions": true,
    "resolveJsonModule": true,
    "isolatedModules": true,
    "verbatimModuleSyntax": true,
    "noEmit": true,
    "strict": true,
    "noUncheckedIndexedAccess": true,
    "skipLibCheck": true,
    "types": ["node", "vite/client"],
    "tsBuildInfoFile": "./node_modules/.tmp/tsconfig.node.tsbuildinfo"
  },
  "include": ["vite.config.ts"]
}
```
Type-checks only `vite.config.ts`, which runs in Node (`types: ["node", ...]`).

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
The entry point: mounts `App` into `<div id="root">` of `index.html` inside `StrictMode` and loads `src/styles.css` (step 7).

**File: `index.html`**
```html
<!doctype html>
<html lang="en">
  <head>
    <meta charset="UTF-8" />
    <meta name="viewport" content="width=device-width, initial-scale=1.0" />
    <title>Accessibility lab</title>
  </head>
  <body>
    <div id="root"></div>
    <script type="module" src="/src/main.tsx"></script>
  </body>
</html>
```
`lang="en"` tells screen readers which pronunciation rules to use; the `<title>` is the first thing a screen reader announces.

**File: `vite.config.ts`**
```typescript
import react from '@vitejs/plugin-react';
import { defineConfig } from 'vite';

export default defineConfig({
  plugins: [react()],
  server: { host: 'localhost', port: 5173, strictPort: true },
});
```
Install, in the project folder (all files above saved):
```bash
npm install --no-audit --no-fund
```
Expected result: after a minute or so a line like `added 250 packages in 30s` (typical; the number varies), a `node_modules` folder and a `package-lock.json`.

### React step 3. Lint rules
**File: `eslint.config.js`**
```javascript
import js from '@eslint/js';
import { defineConfig, globalIgnores } from 'eslint/config';
import jsxA11y from 'eslint-plugin-jsx-a11y';
import reactHooks from 'eslint-plugin-react-hooks';
import globals from 'globals';
import tseslint from 'typescript-eslint';

export default defineConfig([
  globalIgnores(['dist']),
  js.configs.recommended,
  tseslint.configs.recommended,
  reactHooks.configs.flat.recommended,
  jsxA11y.flatConfigs.recommended,
  { files: ['src/**/*.{ts,tsx}'], languageOptions: { globals: globals.browser } },
]);
```
`jsxA11y.flatConfigs.recommended` is the plugin's recommended rule set in flat-config form. It looks only at JSX text: it knows that `<img>` needs `alt` but cannot know what your component renders for a prop named `src`. It checks your own components only if you tell it which ones act as DOM elements (setting `components`/`settings`, see its README); do that for your design-system `Button` and `TextField` when you use them widely.

### React step 4. The runtime audit
**File: `src/a11y/audit.ts`**
```typescript
import axe from 'axe-core';

const tags = ['wcag2a', 'wcag2aa', 'wcag21a', 'wcag21aa', 'wcag22aa'];

async function runAudit(): Promise<void> {
  const results = await axe.run(document, { runOnly: { type: 'tag', values: tags } });
  if (results.violations.length === 0) {
    console.info('axe: no violations found by the automated rules');
    return;
  }
  for (const violation of results.violations) {
    console.warn(
      `axe: ${violation.id} (${violation.impact ?? 'unknown'}): ${violation.help}`,
      violation.nodes.map((node) => String(node.target)),
      violation.helpUrl,
    );
  }
}

// Re-run one second after the page stops changing. Returns a function that stops the audit.
export function startAudit(): () => void {
  let timer: number | undefined;
  const schedule = () => {
    window.clearTimeout(timer);
    timer = window.setTimeout(() => void runAudit(), 1000);
  };
  const observer = new MutationObserver(schedule);
  observer.observe(document.body, { childList: true, subtree: true, attributes: true });
  schedule();
  return () => {
    observer.disconnect();
    window.clearTimeout(timer);
  };
}
```
- `axe.run(context, options)` returns a promise of results; `results.violations` is a list, each with an `id`, an `impact`, a `help` text, a `helpUrl` and the `nodes` that failed. Passing `document` audits the whole page, including page-level rules such as the document title and the `lang` attribute (a `document.body` context would skip them).
- `runOnly` with `type: 'tag'` selects rules by WCAG tag. Here: levels A and AA of WCAG 2.0, 2.1 and 2.2.
- The `MutationObserver` watches for DOM changes; the debounce (clear the old timer, start a new one) means one audit after a burst of changes instead of one per change.

### React step 5. Announcements
**File: `src/a11y/Announcer.tsx`**
```tsx
import { createContext, useCallback, useContext, useState, type ReactNode } from 'react';

type Announce = (message: string) => void;

const AnnounceContext = createContext<Announce>(() => {});

export function AnnouncerProvider({ children }: { children: ReactNode }) {
  const [message, setMessage] = useState('');

  // Clearing first makes a repeated message count as a change, so it is announced again.
  const announce = useCallback((next: string) => {
    setMessage('');
    window.setTimeout(() => setMessage(next), 50);
  }, []);

  return (
    <AnnounceContext value={announce}>
      {children}
      <div role="status" className="visually-hidden">
        {message}
      </div>
    </AnnounceContext>
  );
}

export function useAnnounce(): Announce {
  return useContext(AnnounceContext);
}
```
`role="status"` is a polite live region: screen readers read changes when the user is idle. The region is always in the page, as the recap said. In React 19 a context object can be used directly as the provider element (`<AnnounceContext value=...>`). The region is hidden visually with a CSS technique that keeps it available to assistive technology (see `.visually-hidden` below); `display: none` would remove it from the accessibility tree.

### React step 6. The panel
**Predict before you run:** a user deletes the focused "Remove" button with the keyboard. Where is keyboard focus afterwards if the code does nothing special? Write it down, then read `remove`.

**File: `src/TaskPanel.tsx`**
```tsx
import { useRef, useState, type FormEvent } from 'react';
import { useAnnounce } from './a11y/Announcer';

type Task = { id: number; title: string };

export function TaskPanel() {
  const announce = useAnnounce();
  const headingRef = useRef<HTMLHeadingElement>(null);
  const [tasks, setTasks] = useState<Task[]>([
    { id: 1, title: 'Write the release notes' },
    { id: 2, title: 'Book the review meeting' },
  ]);
  const [title, setTitle] = useState('');
  const [nextId, setNextId] = useState(3);

  function add(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const clean = title.trim();
    if (clean === '') return;
    setTasks((current) => [...current, { id: nextId, title: clean }]);
    setNextId(nextId + 1);
    setTitle('');
    announce(`Task added: ${clean}`);
  }

  function remove(task: Task) {
    setTasks((current) => current.filter((candidate) => candidate.id !== task.id));
    announce(`Task removed: ${task.title}`);
    headingRef.current?.focus();
  }

  return (
    <section aria-labelledby="tasks-heading">
      <h2 id="tasks-heading" tabIndex={-1} ref={headingRef}>
        Tasks
      </h2>
      <form onSubmit={add}>
        <label htmlFor="new-task">New task</label>{' '}
        <input id="new-task" value={title} onChange={(event) => setTitle(event.target.value)} />{' '}
        <button type="submit">Add task</button>
      </form>
      <ul>
        {tasks.map((task) => (
          <li key={task.id}>
            {task.title}{' '}
            <button type="button" aria-label={`Remove ${task.title}`} onClick={() => remove(task)}>
              <span aria-hidden="true">×</span>
            </button>
          </li>
        ))}
      </ul>
    </section>
  );
}
```
Answer to the prediction: when the focused element is removed from the page, focus falls back to the document body and a keyboard user must start from the top. `tabIndex={-1}` makes the heading focusable by code but not part of the Tab order; `headingRef.current?.focus()` moves focus there. The remove button has an accessible name that includes the task (`Remove Write the release notes`), because ten buttons that all say "×" are indistinguishable in a list of controls; the `×` itself is hidden from assistive technology with `aria-hidden`.

### React step 7. The app shell and styles
**File: `src/App.tsx`**
```tsx
import { useEffect } from 'react';
import { AnnouncerProvider } from './a11y/Announcer';
import { TaskPanel } from './TaskPanel';

export default function App() {
  useEffect(() => {
    let stop: (() => void) | undefined;
    let cancelled = false;
    if (import.meta.env.DEV) {
      void import('./a11y/audit').then((module) => {
        if (!cancelled) stop = module.startAudit();
      });
    }
    return () => {
      cancelled = true;
      stop?.();
    };
  }, []);

  return (
    <AnnouncerProvider>
      <a className="skip-link" href="#main">
        Skip to main content
      </a>
      <header>
        <p className="brand">Accessibility lab</p>
      </header>
      <main id="main" tabIndex={-1}>
        <h1>Accessibility at scale</h1>
        <TaskPanel />
      </main>
      <footer>
        <p>Teaching example, no real data.</p>
      </footer>
    </AnnouncerProvider>
  );
}
```
`import.meta.env.DEV` is replaced by `false` in a production build, and the bundler removes the dead `if` block, including the dynamic `import('./a11y/audit')`; so `axe-core` never ships. The import sits inside a positive `if (import.meta.env.DEV)` block on purpose: that is the shape Vite documents for tree-shaking development-only code. You will verify the result in React step 9. The `cancelled` flag matters because React's Strict Mode runs effects twice in development: the first cleanup must not leave an observer running (the promise from the first run may resolve after that cleanup). Landmarks (`header`, `main`, `footer`) let screen-reader users jump between regions; the skip link is the first focusable element and jumps over repeated content.

**File: `src/styles.css`**
```css
:root {
  color-scheme: light dark;
  font-family: system-ui, sans-serif;
}

header,
main,
footer {
  max-width: 40rem;
  margin: 0 auto;
  padding: 0.5rem 1rem;
}

.brand {
  font-weight: 700;
}

ul {
  list-style: none;
  padding: 0;
}

li {
  margin: 0.5rem 0;
}

button,
input {
  font: inherit;
  padding: 0.4rem 0.8rem;
  transition: background-color 200ms;
}

.visually-hidden {
  position: absolute;
  width: 1px;
  height: 1px;
  margin: -1px;
  padding: 0;
  overflow: hidden;
  clip-path: inset(50%);
  white-space: nowrap;
}

.skip-link {
  position: absolute;
  left: 0.5rem;
  top: -4rem;
  padding: 0.5rem 1rem;
  background: Canvas;
  color: LinkText;
  border: 2px solid currentColor;
}

.skip-link:focus {
  top: 0.5rem;
}

:focus-visible {
  outline: 3px solid light-dark(#0759aa, #8ec5ff);
  outline-offset: 2px;
}

@media (forced-colors: active) {
  :focus-visible {
    outline-color: Highlight;
  }
}

@media (prefers-reduced-motion: reduce) {
  * {
    transition: none !important;
    animation: none !important;
  }
}
```
`Canvas`, `LinkText` and `Highlight` are CSS system colours: they follow the user's theme, including forced-colours (high contrast) mode. `light-dark(#0759aa, #8ec5ff)` returns the first colour in a light scheme and the second in a dark one (it needs `color-scheme: light dark`, set at the top); a single dark-blue ring would have a contrast ratio of about 2.7:1 against a dark page background, below the 3:1 that WCAG 1.4.11 asks for focus indicators, while the light blue gives about 10:1. The `prefers-reduced-motion` rule is one of the few places where `!important` is the right tool: it is a user setting that must win.

### React step 8. Lint and run
In the project folder:
```bash
npm run lint
```
Expected output (typical): the two npm echo lines (`> a11y-lab@1.0.0 lint`, `> eslint src`), then nothing; exit code 0.
```bash
npm run dev
```
Expected output: Vite prints `Local: http://localhost:5173/` (typical wording). Open `http://localhost:5173/` in Chrome or Edge with the browser console open (F12, Console tab). Expected result: after about a second the console shows `axe: no violations found by the automated rules` (an info line). If your browser or extensions add something, you may see warnings starting with `axe:`; read the `helpUrl` it prints. Try the page by keyboard only: Tab goes to the skip link (it slides into view), then the input, then "Add task", then the two remove buttons. Press Enter on a remove button: the task disappears and focus is on "Tasks". With a screen reader, listen for "Task removed: ..." and for the heading: moving focus can make the screen reader speak the heading first and the polite announcement after it, or cut one of them; if that happens in your reader, that is a real finding to note in your checklist.

### React step 9. Prove axe is not in the production build
Stop the server (Ctrl+C), then in the project folder:
```bash
npm run build
```
Expected result (typical): tsc passes and Vite prints a list of files in `dist/assets`: one HTML file, one CSS file and one JavaScript file. There is **no separate chunk for the audit**. To be sure, search the output:

Windows PowerShell (`-List` prints one entry per matching file, not the huge minified line):
```powershell
Select-String -Path dist/assets/*.js -Pattern "axe-core" -SimpleMatch -List | Select-Object Path
```
macOS/Linux:
```bash
grep -l "axe-core" dist/assets/*.js
```
Expected result: no output. `axe-core` writes its own name into its source (for example in its version and rule metadata), so a match means the library is in the bundle, and you have shipped a large testing tool to every user: check that the audit import is behind `import.meta.env.DEV`. If you want a second proof, compare the size of `dist/assets/*.js` with the size you get after removing the audit import.

### React step 10. Break it on purpose
Replace `src/TaskPanel.tsx` with the starter, then run `npm run lint`. To get the starter, copy `exercise/starter/react/src/TaskPanel.tsx` from the source folder over it (Windows PowerShell: `Copy-Item <source-folder>\exercise\starter\react\src\TaskPanel.tsx src\TaskPanel.tsx -Force`; macOS/Linux: `cp <source-folder>/exercise/starter/react/src/TaskPanel.tsx src/TaskPanel.tsx`), or build it by hand with the three region replacements shown in "Try it (React)". Typical output (typical; the wording comes from the plugin source and may differ between versions; the line and column numbers are those of the starter file):
```text
<project>/src/TaskPanel.tsx
  39:9   error  A form label must be associated with a control.   jsx-a11y/label-has-associated-control
  48:13  error  Visible, non-interactive elements with click handlers must have at least one keyboard listener   jsx-a11y/click-events-have-key-events
  48:13  error  Static HTML elements with event handlers require a role   jsx-a11y/no-static-element-interactions
  53:7   error  Anchor used as a button. Anchors are primarily expected to navigate. Use the button element instead. Learn more: https://github.com/jsx-eslint/eslint-plugin-jsx-a11y/blob/HEAD/docs/rules/anchor-is-valid.md   jsx-a11y/anchor-is-valid
```
The unlabelled input is also something the runtime audit would flag (the label exists but is not connected). That is the point of the layers: the same defect is seen twice, from two sides.

## How it works
1. **Focus is the cursor of keyboard and screen reader users.** If it is lost (a removed element, a `disabled` button, a page change) the user has to start from the top. Every action that changes the page must leave focus in a sensible place.
2. **Live regions** are elements the screen reader watches. A change to their text is spoken without moving focus. Use them for the outcome of an action ("Deleted"), not for decoration or for every keystroke; too many announcements make a page unusable. The region must already exist when its text changes, so both tracks render it at start-up.
3. **Native elements first.** The native `<dialog>` gives focus trap, Escape, inert background and focus return for free; the browser is faster, better tested and consistent with other sites.
4. **Shared providers and components turn rules into defaults.** `provideRouteFocus` (Angular) is the pattern: behaviour added once at the root. A design-system component that requires a `label` (React) makes a field without a name impossible.
5. **Automated tools run rules over what they are given.** `jsx-a11y` reads the syntax tree; `axe-core` reads the live page (computed styles, the accessibility tree). They find missing names, low contrast on known backgrounds, invalid ARIA, duplicate ids and missing language. They cannot judge whether alternative text is *good*, whether the focus order is *logical*, or whether a custom control works with a screen reader.

**Misconception:** "axe reports zero violations, so we are accessible." Automated rules cover only part of WCAG; the rest needs a person using the keyboard, a screen reader, zoom and a small viewport. Treat a green audit as "no known automated failures".

### Why this, not that (ADR 11: dialogs, announcements and how much to automate)
| Option | For | Against |
|---|---|---|
| Native `<dialog>` with `showModal()` | Focus trap, Escape, inert background and focus return for free | Styling the backdrop and animations needs modern CSS |
| A library dialog (Angular CDK or Material, a React headless library) | Battle-tested, stacking and positioning | A dependency and its look; you still own the content's accessibility |
| A hand-built `div` dialog | Total control | The most common source of dialog bugs: trap, inert, Escape, labelling and focus return are yours |
| A yearly external audit only | Expert eyes | Defects live for months |
| Lint in CI plus an axe audit in development, plus a manual checklist per release | Catches most patterns early; the checklist covers the rest | A checklist costs time per release; someone must own triage |

**Decision:** native elements, shared components, lint and the in-browser audit, and a named owner with a manual checklist. End-to-end audits in CI are a tool choice outside this lesson (they add a browser-automation dependency).

### The audit process at scale
| Layer | What | When | Who |
|---|---|---|---|
| Component contract | Accessible name, keyboard behaviour, focus and contrast documented per design-system component | When the component is written | Design-system team |
| Automated checks | Lint in CI; axe in development and in end-to-end tests if you have them | Every change | Every developer |
| Keyboard pass | Tab through: no traps, visible focus, logical order, Escape closes layers | Every feature before merge | The author and the reviewer |
| Screen reader pass | One screen reader per platform on key journeys | Before release and when journeys change | Accessibility champion or QA |
| Zoom, reflow, motion, colour, text spacing | 200 percent zoom and a 320 pixel viewport (WCAG 1.4.4, 1.4.10); reduced motion and forced colours; increased spacing | Before release and on design-system changes | QA |
| Full audit by specialists | Against WCAG 2.2 AA, with user testing involving people with disabilities | At least yearly | External or internal specialists |
| Tracking | Findings with severity, owner and due date; an accessibility statement | Continuous | Product owner |

Triage by **impact on users** (can a task be completed at all?) before by rule number.

## When not to use this
- A custom dialog when the native element covers the need (it nearly always does).
- Live regions for things the user can already see and reach with focus; `assertive` announcements for ordinary status (they interrupt speech; reserve them for errors).
- The axe audit on every page of a large app in production: it is slow and ships tooling users do not need. Keep it in development or in CI (both tracks gate it).
- Moving focus on every navigation when the route change is not a page change (a tab strip that happens to use routes): focus the new panel or leave focus on the control.
- Suppressing a lint rule to ship faster unless you write the reason and a ticket. Do not read "no violations" as a compliance statement: conformance claims need a defined scope and a manual evaluation.

## Failure modes to review
| Failure | What it looks like | Guard |
|---|---|---|
| Focus lost after deletion, a `disabled` change or a route change | Tab starts from the top of the page | Decide where focus goes before removing or disabling; prefer `aria-disabled` on the control just pressed |
| Focus moved on first load | The skip link and the start of the page are skipped | Skip the first navigation |
| Live region added with its text, or announcement spam | Nothing is spoken, or every keystroke speaks | Create regions at start-up; announce outcomes, not intermediate states; one mechanism per event |
| Sticky header hides focus | Tabbing scrolls the focused control under the header | `scroll-padding-top`; test with the header present |
| Dialog without a name | A screen reader says only "dialog" | `aria-labelledby` to the heading |
| Accessible name contradicts the visible text | Voice-control users cannot say what they see | Make the name contain the visible text (WCAG 2.5.3, Label in Name) |
| Colour-only status | Red or green with no text | Tone plus words |
| Automated checks treated as the test | "axe is green" ends the discussion | Keep the manual rows of the audit table in the definition of done |
| Lint disabled for a "temporary" fix; audit noise ignored | An error group appears in a later audit | A reason and a ticket on every disable comment; keep the console baseline at zero |
| Component library drift | One team patches the dialog locally | The design system owns it; changes go through its contract |

## Measurements to take
1. **Automated:** run the audit on every key route and record violations per rule over time (and, for React, `jsx-a11y` errors in CI and the number of rule-disable comments). The trend matters, not one reading.
2. **Keyboard:** for each key journey, write down whether you can complete it with Tab, Shift+Tab, Enter, Space and Escape only, and where it stops.
3. **Contrast:** measure every text and UI colour pair that is not a design-system token (4.5:1 for normal text, 3:1 for large text and component boundaries, WCAG 1.4.3 and 1.4.11).
4. **Screen reader:** for each journey record what the screen reader says at each step (the actual words); compare two screen readers.
5. **Zoom and reflow:** at 200 percent zoom and 320 CSS pixels wide, record any loss of content or horizontal scrolling.
6. **Process:** open accessibility issues by severity and their age; support requests tagged accessibility, per release.

## Production checklist
- [ ] Every page has a `lang`, a unique `title`, one `h1` in `main`, landmarks, and a skip link that works.
- [ ] Route changes or deletions move focus to a stable heading, except on the first load; the change is announced where it is not obvious.
- [ ] Dialogs are native or from the design system; each has a name, a safe initial focus, Escape and focus return.
- [ ] Status changes are announced politely; errors assertively; nothing else.
- [ ] Targets are at least 24 by 24 CSS pixels; focus is always visible and never hidden by sticky content; reduced motion and forced colours were tested.
- [ ] Lint runs in CI and blocks merging; the audit runs in development only, and the production bundle was checked for it.
- [ ] The manual checklist is attached to the release template with an owner; there is a feedback channel, a severity table with deadlines, and a published accessibility statement where the law or the customer requires one.

## Try it
Do the exercise of your track.

### Try it (Angular)
Starter file: `exercise/starter/angular/src/app/pages/about.ts` (copy it over the project file, or replace the content of your `about.ts` with this text).

**File: `exercise/starter/angular/src/app/pages/about.ts`**
```ts
import { ChangeDetectionStrategy, Component, signal } from '@angular/core';

@Component({
  selector: 'app-about',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <h1>About</h1>
    <p>This page exists to show that focus moves to the heading after a navigation.</p>
    <button type="button" (click)="subscribe()" [disabled]="subscribed()">Subscribe to updates</button>
  `
})
export class About {
  protected readonly subscribed = signal(false);

  // TODO 1: inject the Announcer from '../a11y/announcer'.
  // TODO 2: after the signal is set, announce "Subscribed to updates." (polite).
  // TODO 3: a button that becomes `disabled` while it has focus can lose keyboard focus (browsers differ), and the user loses their place.
  //         Replace [disabled] by [attr.aria-disabled]="subscribed()" and make subscribe() do nothing when already subscribed.
  protected subscribe(): void {
    this.subscribed.set(true);
  }
}
```
1. **Guided:** the About page has a "Subscribe to updates" button that is disabled after use. Follow the three TODOs: inject the `Announcer`, announce "Subscribed to updates.", and replace `disabled` by `aria-disabled` so keyboard focus is not lost. Predict what a keyboard user experiences with `disabled` before you change it.
2. **Change:** add an error path to the delete flow: if the "server" rejects (simulate it with `Math.random()` being below 0.3 inside `remove`), keep the task, keep the dialog closed, and announce **assertively**: "Could not delete <title>". Where should focus go in that case, and why?
3. **Stretch (optional):** write the accessibility acceptance criteria for a new "Edit task" dialog containing a form with a required title field: how are errors announced, where does focus go on a failed submit, and what does Escape do when the form has unsaved changes?

<details><summary>Solution</summary>

**File: `exercise/solution/angular/src/app/pages/about.ts`**
```ts
import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { Announcer } from '../a11y/announcer';

@Component({
  selector: 'app-about',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <h1>About</h1>
    <p>This page exists to show that focus moves to the heading after a navigation.</p>
    <button type="button" (click)="subscribe()" [attr.aria-disabled]="subscribed()">Subscribe to updates</button>
  `
})
export class About {
  private readonly announcer = inject(Announcer);
  protected readonly subscribed = signal(false);

  // aria-disabled keeps the button focusable: a button that becomes disabled while it has focus can lose that focus.
  protected subscribe(): void {
    if (this.subscribed()) {
      return;
    }
    this.subscribed.set(true);
    this.announcer.announce('Subscribed to updates.');
  }
}
```
With `disabled`, the pressed button leaves the Tab order; browsers differ in what happens to focus (it can fall back to the page, or stay on a control that no longer receives key events), and either way a keyboard user loses their place. With `aria-disabled` the button keeps focus; the handler ignores the press. The cost: `aria-disabled` does not stop clicks by itself and does not change the look: style `[aria-disabled='true']` yourself. Rung 2: focus should stay on the opener (the Delete button of the same task), because the user's context is unchanged; the assertive message explains the failure. Rung 3: validation errors are linked with `aria-describedby` and also summarised in an error summary that receives focus after a failed submit (see Angular 201 lesson 09); Escape closes the dialog only after confirming that unsaved changes are discarded, or the form autosaves.

</details>

### Try it (React)
**Rung 1, guided.** Starter in place (React step 10; it lists problems marked `TODO 1` to `TODO 3`), run `npm run lint`. Fix them one by one (a label tied to its input, a real button with an accessible name, a link that goes nowhere replaced by what it should be). Goal: `npm run lint` prints nothing and the page behaves as before.

No download? Start from the React step 6 file and replace three regions so they read exactly like this. The form label and input:
```tsx
        {/* TODO 1: connect this label to the input (htmlFor and id). */}
        <label>New task</label>{' '}
        <input value={title} onChange={(event) => setTitle(event.target.value)} />{' '}
```
The remove control inside the `li`:
```tsx
            {/* TODO 2: a div is not a button. Use a real button with an accessible name. */}
            <div onClick={() => remove(task)}>×</div>
```
And, after the closing `</ul>`:
```tsx
      {/* TODO 3: this link goes nowhere. Make it a button or give it a real address. */}
      <a href="#" onClick={() => announce('Help is not written yet')}>
        Help
      </a>
```
Then fix the three regions again without looking at React step 6.

**Rung 2, change.** Add an "Undo" action: after a removal, announce "Task removed: X. Press Undo to restore it." and show an Undo button that restores the task and returns focus to the restored item's remove button. Keep lint clean and test it by keyboard.

**Rung 3, stretch (no single answer).** Write the severity table for your team (what is a blocker, what can wait, how many days each gets) and name who owns accessibility triage. Justify in two sentences why that role should not be "the last developer who touched it".

<details><summary>Solution (rung 1)</summary>

**File: `src/TaskPanel.tsx`** (changed parts of the starter)
```tsx
        <label htmlFor="new-task">New task</label>{' '}
        <input id="new-task" value={title} onChange={(event) => setTitle(event.target.value)} />{' '}
```
```tsx
            <button type="button" aria-label={`Remove ${task.title}`} onClick={() => remove(task)}>
              <span aria-hidden="true">×</span>
            </button>
```
```tsx
      <button type="button" onClick={() => announce('Help is not written yet')}>
        Help
      </button>
```
A control that performs an action is a `button`; a control that navigates is a link with a real address. The starter's `div` is neither focusable nor operable by keyboard; the `#` link claims to navigate but does not.
</details>

## Check yourself
1. Angular: why does `provideRouteFocus` skip the first navigation? <details><summary>Answer</summary>Moving focus on the initial load would bypass the skip link and the start of the page; focus management is for later page changes.</details>
2. Why do the Delete buttons carry a visually hidden task title or an `aria-label` that includes it? <details><summary>Answer</summary>So each button has a unique accessible name; otherwise a screen reader's list of buttons contains identical entries.</details>
3. What is wrong with a `disabled` attribute on the button the user just pressed? <details><summary>Answer</summary>A disabled button cannot be reached by Tab and can lose focus, so the keyboard user loses their position; use `aria-disabled` and ignore the press.</details>
4. React: which layer catches `<div onClick>`, and which catches a contrast problem from a CSS variable? <details><summary>Answer</summary>Lint catches the `div`; the runtime audit catches contrast (it needs computed styles).</details>
5. Name two things automated tools cannot judge. <details><summary>Answer</summary>Whether alternative text is meaningful, whether the focus order is logical, whether a custom control works with a screen reader.</details>

## Common mistakes

### Common mistakes (Angular)
| Symptom or error text | Cause | Fix |
|---|---|---|
| Typical message: `Property 'showModal' does not exist on type ...` | The element reference is typed as a generic `HTMLElement` | Use `ElementRef<HTMLDialogElement>` as in `dialog.ts` |
| The skip link navigates to the home page | A plain `href="#main"` combined with `<base href="/">` resolves against the base | Use the click handler that focuses `main` (as in `app.ts`) |
| Focus does not move to the heading after navigation | The page has no `h1` inside `main`, or `provideRouteFocus()` is not in `app.config.ts` | Add one `h1`; check the providers |
| The dialog does not open | `open()` was called before the view existed, or it is already open | Call it from an event handler; the code ignores a second open |
| The announcement is not read | Some screen readers need the region to exist before the change, or are muted in the browser | Keep `Announcer` injected from start-up; test with another screen reader |
| The audit panel button does nothing | `axe-core` was not installed (`npm install` not run), so the dynamic import fails; the browser console shows the error | Run `npm install` and reload |
| The browser or axe reports duplicate ids | Two dialogs share the same hard-coded `id` | Use generated ids as in `dialog.ts` |

### Common mistakes (React)
| Symptom or error text | Cause | Fix |
|---|---|---|
| Lint is clean but the page fails keyboard use | Lint cannot see runtime behaviour or custom components | Run the manual checklist; configure the plugin for your components |
| Typical TypeScript message: cannot find module `axe-core` | It was not installed (or `npm install` was skipped) | Run `npm install` |
| No `axe:` line in the console | You are on the production build (`npm run preview`) or the console filter hides Info | Use `npm run dev`; clear console filters |
| The skip link is never visible | `top: -4rem` is not overridden on focus | Check the `.skip-link:focus` rule and that the link is the first focusable element |
| `npm.ps1 cannot be loaded` (Windows) | Execution policy | Use `npm.cmd` |

## Best practice
Build accessibility into shared components and providers, use native elements first, manage focus on every change that can remove or replace the focused element, and treat automated checks as the floor, not the audit. Source: W3C, WCAG 2.2 https://www.w3.org/TR/WCAG22/ ; WAI-ARIA Authoring Practices Guide https://www.w3.org/WAI/ARIA/apg/ ; W3C WAI, Web Accessibility Evaluation Tools and Easy Checks https://www.w3.org/WAI/test-evaluate/ ; Angular, Accessibility in Angular https://angular.dev/best-practices/a11y

## Summary
- You built focus management, live-region announcements and (Angular) a native dialog once, in shared code.
- You layered checks: lint, a development audit and a manual checklist, and saw what each can and cannot find.
- You set an audit process with owners, severities and deadlines.

## Next lesson
12. Observability: logs, errors and traces from the browser, with redaction and a collector.

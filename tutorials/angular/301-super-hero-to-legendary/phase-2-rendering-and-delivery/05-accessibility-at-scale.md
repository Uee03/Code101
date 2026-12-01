---
track: angular
level: 301
phase: 2
phase_name: rendering-and-delivery
lesson: "05"
title: "Accessibility at scale: focus, announcements, dialogs and audits"
time: "90-110 min"
prerequisites: ["angular-301-02", "angular-201-09"]
versions: { node: "26.13.1", angular: "22.3.0", typescript: "6.0.3", rxjs: "7.8.2", axe-core: "4.14.1" }
verified: not yet run
source: source/angular/301-super-hero-to-legendary/phase-2-rendering-and-delivery/05-accessibility-at-scale/
assets: []
---

# 05. Accessibility at scale: focus, announcements, dialogs and audits

> **Draft: written but not yet run.** The code and the expected output in this lesson were prepared by reading the code and the official documentation. They have not been executed yet. If something does not behave as described, trust your tool's real output and report it.

## What you will be able to do
- Put accessibility behaviour in **one shared place** (a route-focus provider, an announcer, a dialog component) so that no screen can forget it.
- Manage focus correctly across navigation, dialogs and removed elements.
- Announce changes to screen readers with live regions, and explain when not to.
- Run and organise audits: what automated tools (axe-core) can and cannot find, what must be tested by hand, and how a team triages and tracks findings.

## Recap
1. From Angular 201 lesson 09: why does a single-page app need to move focus after a route change? <details><summary>Answer</summary>The browser does not reload the page, so keyboard and screen reader users stay at their old position and hear nothing about the new page.</details>
2. From lesson 02: why does `ds-card` take the heading level as an input? <details><summary>Answer</summary>The caller knows where the card sits in the page outline; a wrong level breaks navigation by headings.</details>
3. From lesson 03: what does `aria-live="polite"` on the result count do? <details><summary>Answer</summary>A screen reader announces text changes in that element without moving focus, after it finishes what it is saying.</details>

## Why it matters
Accessibility is not a feature of one page; it is a property of the whole system. If every team writes its own dialog, six of ten will trap focus wrongly, four will forget Escape, and two will lose the user's place after closing. At scale you cannot rely on every developer remembering WCAG: you build the behaviour **once**, in shared components and providers, give it tests and an audit routine, and make the right way the easy way. It is also a legal and commercial matter in many markets (accessibility legislation applies to public bodies and, increasingly, to private services). This lesson does not give legal advice; it gives engineering practice.

## What you will build
`a11y-lab`: a two-page app (Tasks, About) with
- `provideRouteFocus()`: after every navigation except the first, focus moves to the page's `h1`;
- `Announcer`: two live regions (polite and assertive) created at start-up;
- `DsDialog`: a dialog built on the native `<dialog>` element;
- a skip link, a sticky header that does not hide focused elements, 44-pixel targets, visible focus and reduced-motion support in `styles.css`;
- a development-only **axe-core** audit panel.

```mermaid
flowchart TD
    N["Router: NavigationEnd (not the first)"] --> F["provideRouteFocus<br/>afterNextRender: focus main h1"]
    A["User deletes a task"] --> D["DsDialog (native dialog)<br/>focus trap, Esc, backdrop"]
    D --> R["close: browser returns focus to the opener"]
    R --> G["opener is gone: focus the heading<br/>and Announcer says 'Deleted ...'"]
```

## Before you start
- Lessons 02 and 04 finished is helpful. Node 26.13.1, Angular 22.3.0, TypeScript 6.0.3, RxJS 7.8.2, `axe-core` 4.14.1 (teaching versions).
- You need a keyboard. A screen reader makes the lesson much better: NVDA (Windows, free), VoiceOver (macOS, built in) or Narrator (Windows, built in). If you have none, do the keyboard steps and read the "Measurements" section.
- Time: 90 to 110 minutes.
- Source pack (optional): every file is shown in full in this lesson, so you can follow without it. The finished code, the exercise starter and the solution are in the
  course repository https://github.com/Uee03/Code101 under `source/angular/301-super-hero-to-legendary/phase-2-rendering-and-delivery/05-accessibility-at-scale/` (on that page choose **Code, Download ZIP**, or run
  `git clone https://github.com/Uee03/Code101.git`).
- No `package-lock.json` is supplied: `npm install` creates it.

## Steps
### Step 1. Create the folders
**File: `terminal in any folder (Windows PowerShell)`**
```powershell
$root = "$HOME/code101/angular301/lesson05"
New-Item -ItemType Directory -Force -Path "$root/src/app/a11y", "$root/src/app/pages", "$root/src/app/dev" | Out-Null
Set-Location $root
```

**File: `terminal in any folder (macOS/Linux)`**
```bash
mkdir -p "$HOME/code101/angular301/lesson05"/src/app/{a11y,pages,dev}
cd "$HOME/code101/angular301/lesson05"
```

### Step 2. Configuration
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

`angular.json`, `tsconfig.json`, `tsconfig.app.json`, `.gitignore` and `src/main.ts` are the same as in earlier lessons (see the closing block). Install:
```bash
npm install --no-audit --no-fund
```

### Step 3. Global styles: the cheap accessibility wins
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

### Step 4. The shared accessibility toolbox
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
Why the native `<dialog>` and `showModal()`: the browser makes the rest of the page inert, traps Tab inside the dialog, closes it on Escape, draws the backdrop and (per the HTML specification) returns focus to the previously focused element when it closes. Re-implementing that with `div`s and `aria-modal` is where most accessibility bugs in custom dialogs come from. `aria-labelledby` ties the dialog's name to its heading. `closed` re-emits the native `close` event, which fires however the dialog was closed (button, Escape, form). The module-level `nextId` counter is fine in the browser; with SSR (lesson 04) a counter shared across requests would produce different ids on server and browser, so prefer a framework-provided id there.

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

### Step 5. Pages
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

### Step 6. The audit helper (development only)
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

### Step 7. The shell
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

## Run it
```bash
npm start
```
Open http://localhost:4200/.

**Predict first** (write down your answers):
1. You press Tab once on a fresh page load. What gets focus, and what do you see?
2. On the Tasks page you delete the second task through the dialog with the keyboard only. Where is focus afterwards?
3. You press the About link with Enter. Where is focus afterwards, and why is it **not** there on the very first page load?

Expected behaviour (derived from the code and the HTML specification; not seen in a browser):
1. The skip link slides into view at the top left ("Skip to main content") with a 2 pixel border and the focus outline. Pressing Enter moves focus to the `main` region (it has `tabindex="-1"`), so the next Tab press goes to the first control inside the page, not back through the navigation.
2. After Tab to a Delete button and Enter, the modal dialog opens, the rest of the page is inert, and focus is on **Cancel**. Tab cycles Cancel, Delete and Close (and wraps); Escape closes the dialog. Choosing Delete closes it, removes the task, the status line changes to "2 tasks", a screen reader says "Deleted Seed the database" (live region), and focus is on the "Tasks" heading.
3. Focus is on the "About" heading (the router finished navigating and `provideRouteFocus` ran after the next render). On the first load it is not moved because `skip(1)` ignores the first navigation: otherwise the skip link would never be reachable.

Try the audit: scroll to the bottom and press **Run audit**. Expected (not run): a count such as "N rule(s) with violations." and a list; because the markup of this lab was written to pass, a clean result ("0 rule(s) with violations.") is the likely outcome, but do not take that as proof of accessibility (see below). Then break something on purpose: in `tasks.ts` remove the `visually-hidden` span from the Delete button and run the audit again. The buttons are then all named "Delete", which is still a valid accessible name, so axe has nothing to report: a real accessibility problem that automation does not catch. To see a violation, make one button empty (`<button type="button"></button>`) and run again; the rule `button-name` should report it.

Production build:
```bash
npm run build
```
Expected: a successful build; `AuditPanel` is part of the code but never rendered, and `axe-core` sits in a lazy chunk that is never requested because `dev` is false.

## How it works
1. **Focus is the cursor of keyboard and screen reader users.** If it is lost (removed element, `disabled` button, page change) the user has to start from the top. Every action that changes the page must leave focus in a sensible place.
2. **Live regions** are elements the screen reader watches. A change to their text is spoken without moving focus. Use them for results of actions ("Deleted"), not for decoration; too many announcements make a page unusable.
3. **The native dialog** moves the work to the browser, which is faster, better tested and consistent with other sites.
4. **Shared providers and components** turn rules into defaults. `provideRouteFocus` is the pattern: behaviour added once at the root.
5. **Automated tools** run rules over the DOM they are given: missing names, low contrast of text on known backgrounds, invalid ARIA, duplicate ids, missing language. They cannot judge whether alternative text is *good*, whether the focus order is *logical*, or whether the page works with a screen reader.

**Misconception:** "if axe reports zero violations, we are accessible." Automated rules cover only part of WCAG; the rest needs a person using the keyboard, a screen reader, zoom and a small viewport.

### Why this, not that (ADR 05: how to build dialogs and announcements)
| Option | For | Against |
|---|---|---|
| Native `<dialog>` with `showModal()` (this lesson) | Focus trap, Escape, inert background, backdrop and focus return for free | Styling the backdrop and animations needs modern CSS; very old browsers lack it |
| Angular CDK dialog or overlay, or Angular Material | Battle-tested, feature rich (stacking, positioning) | A dependency and its look; you still own the content's accessibility |
| A hand-built `div` dialog | Total control | The most common source of dialog bugs: you must build trap, inert, Escape, labelling and focus return yourself |
| CDK `LiveAnnouncer` instead of our `Announcer` | Maintained, tested | A dependency; our 25 lines are enough for two regions |

### The audit process at scale
| Layer | What | When | Who |
|---|---|---|---|
| Component contract | Accessible name, keyboard behaviour, focus, contrast documented per design-system component | When the component is written | Design-system team |
| Automated checks | axe-core in development, and in your end-to-end tests if you have them | Every change | Every developer |
| Manual keyboard pass | Tab through, no traps, visible focus, logical order, Escape closes layers | Every feature before merge | The author and the reviewer |
| Screen reader pass | One screen reader per platform on key journeys | Before release and when journeys change | Accessibility champion or QA |
| Zoom and reflow | 200 percent zoom and a 320 pixel wide viewport (WCAG 1.4.4, 1.4.10) | Before release | QA |
| Full audit by specialists | Against WCAG 2.2 AA with user testing involving people with disabilities | At least yearly, or for major redesigns | External or internal specialists |
| Tracking | Findings with severity, owner, due date; an accessibility statement published | Continuous | Product owner |
Triage by **impact on users** (can a task be completed at all?) before by rule number.

## When not to use this
- A custom dialog when the native element covers the need (it nearly always does).
- Live regions for things the user can already see and reach with focus; announcing everything is noise.
- `assertive` announcements for ordinary status: they interrupt speech. Reserve them for errors.
- A development audit panel in a production build: it adds weight and exposes internals (here it is gated by `isDevMode()`).
- Moving focus on every navigation in apps where the route change is not a page change (for example a tab strip that happens to use routes): there, focus the new panel or leave focus on the control.

## Failure modes to review
| Failure | What it looks like | Guard |
|---|---|---|
| Focus lost after deletion or a `disabled` change | After the action, Tab starts from the top of the page | Decide where focus goes before removing or disabling; prefer `aria-disabled` for the control just pressed |
| Focus moved on first load | The skip link and the page's start are skipped | Skip the first navigation (as `provideRouteFocus` does) |
| Double announcement | The heading is focused **and** a live region repeats the title | Use one mechanism per event |
| Announcement not heard | The live region was inserted at the same moment as its text | Create regions at start-up (as `Announcer` does) |
| Sticky header hides focus | Tabbing scrolls the focused control under the header | `scroll-padding-top`; test with the header present |
| Dialog without a name or heading | A screen reader says only "dialog" | `aria-labelledby` to the heading |
| Colour-only status | Red or green with no text | Tone plus words (lesson 02) |
| Automated checks treated as the test | "axe is green" ends the discussion | Keep the manual rows of the audit table in the definition of done |
| Component library drift | One team patches the dialog locally | The design system owns it; changes go through its contract |

## Measurements to take
1. **Automated:** run the audit panel (or axe in your browser extension) on every key route and record the number of violations per rule over time. Trend, not a single reading.
2. **Keyboard:** for each key journey write down whether you can complete it with Tab, Shift+Tab, Enter, Space and Escape only, and whether any focus indicator is ever invisible.
3. **Contrast:** measure every text and UI colour pair that is not a design-system token with a contrast checker (4.5:1 for normal text, 3:1 for large text and component boundaries, WCAG 1.4.3 and 1.4.11).
4. **Screen reader:** for each key journey, record what a screen reader says at each step (write the actual words). Compare two screen readers.
5. **Zoom and reflow:** at 200 percent zoom and at 320 CSS pixels wide, record any loss of content or horizontal scrolling.
6. **Process:** number of open accessibility issues by severity and their age.

## Production checklist
- [ ] Every page has a `lang`, a unique `title`, one `h1` in `main`, landmarks, and a skip link that works with `<base href>`.
- [ ] Route changes move focus to the heading (`provideRouteFocus`), except the first load.
- [ ] Dialogs are native or from the design system; each has a name, a safe initial focus, Escape and focus return.
- [ ] Status changes are announced politely; errors assertively; nothing else.
- [ ] Targets are at least 24 by 24 CSS pixels; focus is always visible and never hidden by sticky content.
- [ ] Reduced motion and forced colours were tested.
- [ ] The audit table above has owners and dates; an accessibility statement is published where the law or the customer requires one.

## Try it
Starter file: `exercise/starter/src/app/pages/about.ts` (copy it over the project file, or replace the content of your `about.ts` with this text).

**File: `exercise/starter/src/app/pages/about.ts`**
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

**File: `exercise/solution/src/app/pages/about.ts`**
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

## Check yourself
1. Why does `provideRouteFocus` skip the first navigation? <details><summary>Answer</summary>Moving focus on the initial load would bypass the skip link and the start of the page; focus management is for later page changes.</details>
2. Why do the three Delete buttons contain a visually hidden span? <details><summary>Answer</summary>So each button has a unique accessible name ("Delete" plus the task title); otherwise a screen reader's list of buttons contains three identical entries.</details>
3. What is wrong with `<button [disabled]="subscribed()">` for the button the user just pressed? <details><summary>Answer</summary>A disabled button cannot be activated or reached by Tab and can lose focus, so the keyboard user loses their position; use `aria-disabled` and ignore the press.</details>
4. Name two things automated tools cannot judge. <details><summary>Answer</summary>Whether alternative text is meaningful, whether the focus order is logical, whether a custom control works with a screen reader.</details>
5. Find the bug: `outline: none` on `a:focus` with no replacement style. <details><summary>Answer</summary>Keyboard users cannot see where they are (WCAG 2.4.7 Focus Visible); keep or replace the indicator, and use `:focus-visible`.</details>

## Common mistakes
| Symptom or error text | Cause | Fix |
|---|---|---|
| Typical message: `Property 'showModal' does not exist on type ...` | The element reference is typed as a generic `HTMLElement` | Use `ElementRef<HTMLDialogElement>` as in `dialog.ts` |
| The skip link navigates to the home page | A plain `href="#main"` combined with `<base href="/">` resolves against the base | Use the click handler that focuses `main` (as in `app.ts`) |
| Focus does not move to the heading after navigation | The page has no `h1` inside `main`, or `provideRouteFocus()` is not in `app.config.ts` | Add one `h1`; check the providers |
| The dialog does not open | `open()` was called before the view existed, or it is already open | Call it from an event handler; the code ignores a second open |
| The announcement is not read | Some screen readers need the region to exist before the change, or are muted in the browser | Keep `Announcer` injected from start-up; test with another screen reader |
| The audit panel button does nothing | `axe-core` was not installed (`npm install` not run), so the dynamic import fails; the browser console shows the error | Run `npm install` and reload |
| The browser or axe reports duplicate ids | Two dialogs share the same hard-coded `id` | Use generated ids as in `dialog.ts` |

## Best practice
Build accessibility into shared components and providers, use native elements first, manage focus on every change that can remove or replace the focused element, and treat automated checks as the floor, not the audit. Source: Angular, Accessibility in Angular https://angular.dev/best-practices/a11y and W3C, WCAG 2.2 https://www.w3.org/TR/WCAG22/ , WAI-ARIA Authoring Practices Guide https://www.w3.org/WAI/ARIA/apg/

## Going further
- Deque, axe-core rules and API: https://github.com/dequelabs/axe-core
- MDN, the `<dialog>` element: https://developer.mozilla.org/en-US/docs/Web/HTML/Element/dialog
- Capstone link: `capstones/web-angular` phase 4 (requirement W-28 and the WCAG 2.2 items of TDD section 7.5) is the place to apply this lesson; lesson 10 uses it as a review target.

## Summary
- You added route focus, announcements and a native dialog in shared code instead of per page.
- You handled focus after removal and after disabling, and announced outcomes politely.
- You ran an automated audit and wrote down what only people can test, with a process to track it.

## Next lesson
06. Micro-frontends with Native Federation: independently built and deployed Angular applications loaded into one shell at run time, and when not to do it.

<details>
<summary>Files that are the same as in earlier lessons (listed so this page is complete)</summary>

**File: `angular.json`** (same as lesson 01)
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

**File: `tsconfig.json`** (same as lesson 03)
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

**File: `.gitignore`**
```
node_modules/
dist/
.angular/
.env
*.log
```

**File: `src/main.ts`**
```ts
import { bootstrapApplication } from '@angular/platform-browser';
import { appConfig } from './app/app.config';
import { App } from './app/app';

bootstrapApplication(App, appConfig)
  .catch((err) => console.error(err));
```

</details>

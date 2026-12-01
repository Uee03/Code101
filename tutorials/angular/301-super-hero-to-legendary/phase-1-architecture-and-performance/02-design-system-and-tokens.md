---
track: angular
level: 301
phase: 1
phase_name: architecture-and-performance
lesson: "02"
title: "A design system with tokens and themes"
time: "80-100 min"
prerequisites: ["angular-301-01", "angular-201-09"]
versions: { node: "26.13.1", angular: "22.3.0", typescript: "6.0.3", rxjs: "7.8.2" }
verified: not yet run
source: source/angular/301-super-hero-to-legendary/phase-1-architecture-and-performance/02-design-system-and-tokens/
assets: []
---

# 02. A design system with tokens and themes

> **Draft: written but not yet run.** The code and the expected output in this lesson were prepared by reading the code and the official documentation. They have not been executed yet. If something does not behave as described, trust your tool's real output and report it.

## What you will be able to do
- Build a small component library whose look comes only from **design tokens** (CSS custom properties in three tiers: primitive, semantic, component).
- Offer light, dark and "follow the system" themes with one `light-dark()` token set, a `data-theme` override and no duplicated dark stylesheet.
- Design component APIs that keep accessibility in the contract (native elements, caller-chosen heading levels, text plus colour, visible focus, target size, reduced motion, forced colours).
- Write the versioning and change policy that makes a design system safe for many teams.

## Recap
1. From lesson 01: which file is the only public surface of a library, and what stops other libraries from importing around it? <details><summary>Answer</summary>`index.ts` (reached through the path alias); the boundary check rejects deep imports.</details>
2. From Angular 201 lesson 09: name two things a focus indicator must do to pass WCAG 2.2 level AA in practice. <details><summary>Answer</summary>Be visible with enough contrast against its surroundings and not be hidden by other content (2.4.7 Focus Visible, 2.4.11 Focus Not Obscured).</details>
3. From Angular 201 lesson 08: why does `OnPush` matter for a component that many pages use? <details><summary>Answer</summary>It is checked only when its inputs, events or signals change, so a library component does not add work to every change detection pass.</details>

## Why it matters
A company with ten Angular apps and no design system has ten slightly different blues, ten focus rings (three of them missing) and a "dark mode" ticket that costs ten sprints. A design system is **a product with customers** (the other teams): it gives them components that are accessible by default, and gives the business one place to change a brand colour. It is also a risk: a bad component API, copied into thirty screens, is thirty times harder to fix. A 301 engineer designs the *contract* (tokens, inputs, naming, versioning) before the pixels.

## What you will build
A single-page **gallery**, `design-system-demo`: a `@acme/ds` library folder with `tokens.css`, a `DsButton` (styles a native `<button>`), a `DsBadge`, a `DsCard`, a `ThemeService` and a `DsThemeSwitcher`. The gallery shows every component in every variant, and it is also the living documentation: if it is not in the gallery, it is not part of the system.

```mermaid
flowchart LR
    P["Tier 1: primitives<br/>--ds-blue-600, --ds-gray-950"] --> S["Tier 2: semantic<br/>--ds-color-accent, --ds-tone-danger-bg"]
    S --> C["Tier 3: component (private)<br/>--_bg, --_fg inside a component"]
    C --> UI["Rendered component"]
    T["data-theme + color-scheme<br/>light-dark() picks the value"] --> S
```

## Before you start
- Lesson 01 finished (the path-alias library layout). Node 26.13.1, Angular 22.3.0, TypeScript 6.0.3 (teaching versions). No router and no HTTP are needed here.
- Time: 80 to 100 minutes.
- Source pack (optional): every file is shown in full in this lesson, so you can follow without it. The finished code, the exercise starter and the solution are in the
  course repository https://github.com/Uee03/Code101 under `source/angular/301-super-hero-to-legendary/phase-1-architecture-and-performance/02-design-system-and-tokens/` (on that page choose **Code, Download ZIP**, or run
  `git clone https://github.com/Uee03/Code101.git`).
- No `package-lock.json` is supplied: `npm install` creates it.
- Browser support: `light-dark()` works in current evergreen browsers. If your support policy includes older ones, check caniuse.com and read "Failure modes" below.

## Steps
### Step 1. Create the folders
**File: `terminal in any folder (Windows PowerShell)`**
```powershell
$root = "$HOME/code101/angular301/lesson02"
New-Item -ItemType Directory -Force -Path "$root/src/app", "$root/src/libs/design-system/src" | Out-Null
Set-Location $root
```

**File: `terminal in any folder (macOS/Linux)`**
```bash
mkdir -p "$HOME/code101/angular301/lesson02"/{src/app,src/libs/design-system/src}
cd "$HOME/code101/angular301/lesson02"
```
Expected result: no output. Open the folder alone in your editor.

### Step 2. Project configuration
Create these files exactly as shown. Three are new compared with lesson 01: `package.json` (no router), `angular.json` (two global style files) and `tsconfig.json` (one alias). The remaining configuration files are repeated unchanged in the closing block of this page.

**File: `package.json`**
```json
{
  "name": "design-system-demo",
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
              "src/libs/design-system/src/tokens.css",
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
The one change from lesson 01: `tokens.css` is a **global style loaded before** the app's own `styles.css`. Tokens must be global because custom properties are inherited down the DOM, and components read them through `var()`.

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
    "module": "preserve",
    "paths": {
      "@acme/ds": ["./src/libs/design-system/src/index.ts"]
    }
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

**File: `src/index.html`**
```html
<!doctype html>
<html lang="en">
<head>
  <meta charset="utf-8">
  <title>Design system gallery</title>
  <base href="/">
  <meta name="viewport" content="width=device-width, initial-scale=1">
  <link rel="icon" href="data:,">
</head>
<body>
  <app-root></app-root>
</body>
</html>
```

**File: `src/styles.css`**
```css
body {
  margin: 0;
  padding: var(--ds-space-4);
  background: var(--ds-color-bg);
  color: var(--ds-color-text);
  font-family: system-ui, sans-serif;
  line-height: 1.5;
}

.row {
  display: flex;
  flex-wrap: wrap;
  gap: var(--ds-space-3);
}
```
Even the app's own CSS uses tokens, never a raw colour.

Install: `npm install --no-audit --no-fund` (creates `package-lock.json`).

### Step 3. The tokens
**File: `src/libs/design-system/src/tokens.css`**
```css
/* Tier 1, primitives: raw values. Components never read these directly. */
:root {
  --ds-white: #ffffff;
  --ds-black: #0b1220;
  --ds-gray-050: #f8f9fb;
  --ds-gray-100: #eef0f3;
  --ds-gray-500: #7a8390;
  --ds-gray-600: #6b7380;
  --ds-gray-900: #1f2329;
  --ds-gray-950: #14161a;
  --ds-blue-300: #8ec1ff;
  --ds-blue-600: #0b5cad;
  --ds-green-300: #8fd9a8;
  --ds-green-700: #1b6e3c;
  --ds-amber-300: #ffd27a;
  --ds-amber-800: #8a4b00;
  --ds-red-300: #ffb4ab;
  --ds-red-700: #b3261e;
}

/* Tier 2, semantic tokens: what a value means. light-dark() picks by the element's color-scheme. */
:root {
  color-scheme: light dark;

  --ds-color-bg: light-dark(var(--ds-white), var(--ds-gray-950));
  --ds-color-surface: light-dark(var(--ds-gray-050), var(--ds-gray-900));
  --ds-color-text: light-dark(var(--ds-black), var(--ds-gray-100));
  --ds-color-border: light-dark(var(--ds-gray-500), var(--ds-gray-600));
  --ds-color-accent: light-dark(var(--ds-blue-600), var(--ds-blue-300));
  --ds-color-on-accent: light-dark(var(--ds-white), var(--ds-black));
  --ds-color-focus: light-dark(var(--ds-blue-600), var(--ds-blue-300));

  --ds-tone-info-bg: light-dark(var(--ds-blue-600), var(--ds-blue-300));
  --ds-tone-info-fg: light-dark(var(--ds-white), var(--ds-black));
  --ds-tone-success-bg: light-dark(var(--ds-green-700), var(--ds-green-300));
  --ds-tone-success-fg: light-dark(var(--ds-white), var(--ds-black));
  --ds-tone-warning-bg: light-dark(var(--ds-amber-800), var(--ds-amber-300));
  --ds-tone-warning-fg: light-dark(var(--ds-white), var(--ds-black));
  --ds-tone-danger-bg: light-dark(var(--ds-red-700), var(--ds-red-300));
  --ds-tone-danger-fg: light-dark(var(--ds-white), var(--ds-black));

  --ds-space-1: 0.25rem;
  --ds-space-2: 0.5rem;
  --ds-space-3: 0.75rem;
  --ds-space-4: 1rem;
  --ds-space-6: 1.5rem;
  --ds-radius-1: 0.25rem;
  --ds-radius-2: 0.5rem;
  --ds-size-target: 2.75rem;
  --ds-focus-width: 3px;
  --ds-motion-fast: 120ms;
}

/* Explicit user choices. With no data-theme attribute the browser setting decides. */
:root[data-theme='light'] {
  color-scheme: light;
}

:root[data-theme='dark'] {
  color-scheme: dark;
}

@media (prefers-reduced-motion: reduce) {
  :root {
    --ds-motion-fast: 0ms;
  }
}

@media (forced-colors: active) {
  :root {
    --ds-color-focus: Highlight;
  }
}
```
- **Tier 1, primitives:** the palette. Named by what they *are* (`blue-600`). Components must not use them, otherwise a rebrand touches every component.
- **Tier 2, semantic:** named by what they *mean* (`accent`, `tone-danger-bg`, `color-focus`). Themes and brands change the mapping here, once.
- **`light-dark(a, b)`** returns `a` when the element's `color-scheme` is light and `b` when it is dark. `color-scheme: light dark` means "follow the browser or operating system setting"; the two `data-theme` rules force one side. Result: one token set, no copy of every colour in a dark block, and the default (no JavaScript at all) already follows the system.
- Each tone has a background **and** a matching foreground token. Always pair them: a token pair is the unit you check for contrast, not a single colour.
- `--ds-size-target: 2.75rem` (44 CSS pixels at the default font size) is larger than the WCAG 2.2 minimum of 24 by 24 (2.5.8, level AA) on purpose: it is the comfortable touch size.
- The two `@media` blocks adapt to user preferences: `prefers-reduced-motion` removes the hover transition, and in `forced-colors` (Windows high contrast) the focus token becomes the system `Highlight` colour.

### Step 4. The button
**File: `src/libs/design-system/src/button.ts`**
```ts
import { ChangeDetectionStrategy, Component, input } from '@angular/core';

export type ButtonVariant = 'primary' | 'secondary' | 'danger';

// A component with an attribute selector styles a native <button>: keyboard, focus and form behaviour stay the browser's.
@Component({
  selector: 'button[dsButton]',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { '[attr.data-variant]': 'variant()' },
  template: '<ng-content />',
  styles: `
    :host {
      --_bg: var(--ds-color-accent);
      --_fg: var(--ds-color-on-accent);
      display: inline-flex;
      align-items: center;
      justify-content: center;
      min-block-size: var(--ds-size-target);
      min-inline-size: var(--ds-size-target);
      padding-inline: var(--ds-space-4);
      border: 2px solid var(--_bg);
      border-radius: var(--ds-radius-2);
      background: var(--_bg);
      color: var(--_fg);
      font: inherit;
      cursor: pointer;
      transition: filter var(--ds-motion-fast);
    }

    :host([data-variant='secondary']) {
      --_bg: transparent;
      --_fg: var(--ds-color-text);
      border-color: var(--ds-color-border);
    }

    :host([data-variant='danger']) {
      --_bg: var(--ds-tone-danger-bg);
      --_fg: var(--ds-tone-danger-fg);
    }

    :host(:hover:not(:disabled)) {
      filter: brightness(1.1);
    }

    :host(:focus-visible) {
      outline: var(--ds-focus-width) solid var(--ds-color-focus);
      outline-offset: 2px;
    }

    :host(:disabled) {
      opacity: 0.6;
      cursor: not-allowed;
    }
  `
})
export class DsButton {
  readonly variant = input<ButtonVariant>('primary');
}
```
Why a component with the selector `button[dsButton]` and not a `<ds-button>` element? A `<ds-button>` would need to re-implement `type`, `disabled`, `form` participation, keyboard activation and the accessibility tree. Styling the **native** element keeps all of that free. The price: only `<button>` elements can use it, and `:host` styles apply to the button itself because the component *is* the button.

`--_bg` and `--_fg` are the **tier 3** (component) tokens: private, underscore-prefixed, set per variant, never referenced outside this file. The variants only change those two variables.

`:host(:disabled)` lowers the opacity. Disabled controls are exempt from the WCAG contrast rule, but still check that disabled looks different without relying on colour alone (the not-allowed cursor helps mouse users only).

### Step 5. Badge, card, theme
**File: `src/libs/design-system/src/badge.ts`**
```ts
import { ChangeDetectionStrategy, Component, input } from '@angular/core';

export type BadgeTone = 'info' | 'success' | 'warning' | 'danger';

// The tone adds colour; the words inside the badge carry the meaning. Never use a badge with only a colour.
@Component({
  selector: 'ds-badge',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { '[attr.data-tone]': 'tone()' },
  template: '<ng-content />',
  styles: `
    :host {
      --_bg: var(--ds-tone-info-bg);
      --_fg: var(--ds-tone-info-fg);
      display: inline-block;
      padding: var(--ds-space-1) var(--ds-space-3);
      border: 1px solid transparent;
      border-radius: var(--ds-radius-2);
      background: var(--_bg);
      color: var(--_fg);
      font-size: 0.875rem;
      font-weight: 600;
    }

    :host([data-tone='success']) {
      --_bg: var(--ds-tone-success-bg);
      --_fg: var(--ds-tone-success-fg);
    }

    :host([data-tone='warning']) {
      --_bg: var(--ds-tone-warning-bg);
      --_fg: var(--ds-tone-warning-fg);
    }

    :host([data-tone='danger']) {
      --_bg: var(--ds-tone-danger-bg);
      --_fg: var(--ds-tone-danger-fg);
    }
  `
})
export class DsBadge {
  readonly tone = input<BadgeTone>('info');
}
```
`border: 1px solid transparent` is a deliberate trick: in forced-colours mode the browser replaces backgrounds, and a transparent border becomes a visible outline, so the badge keeps a shape.

**File: `src/libs/design-system/src/card.ts`**
```ts
import { ChangeDetectionStrategy, Component, input } from '@angular/core';

// The heading level is part of the API: a component cannot know where it sits in the page outline, the caller can.
@Component({
  selector: 'ds-card',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <section>
      @switch (level()) {
        @case (3) {
          <h3>{{ heading() }}</h3>
        }
        @case (4) {
          <h4>{{ heading() }}</h4>
        }
        @default {
          <h2>{{ heading() }}</h2>
        }
      }
      <ng-content />
    </section>
  `,
  styles: `
    section {
      margin-block: var(--ds-space-4);
      padding: var(--ds-space-4);
      border: 1px solid var(--ds-color-border);
      border-radius: var(--ds-radius-2);
      background: var(--ds-color-surface);
    }

    h2,
    h3,
    h4 {
      margin-block-start: 0;
    }
  `
})
export class DsCard {
  readonly heading = input.required<string>();
  readonly level = input<2 | 3 | 4>(2);
}
```

**File: `src/libs/design-system/src/theme.service.ts`**
```ts
import { DOCUMENT, Injectable, effect, inject, signal } from '@angular/core';

export type Theme = 'system' | 'light' | 'dark';

const STORAGE_KEY = 'ds-theme';

@Injectable({ providedIn: 'root' })
export class ThemeService {
  private readonly document = inject(DOCUMENT);
  readonly theme = signal<Theme>(this.read());

  constructor() {
    effect(() => {
      const theme = this.theme();
      this.document.documentElement.dataset['theme'] = theme;
      try {
        localStorage.setItem(STORAGE_KEY, theme);
      } catch {
        // Storage can be blocked (private mode, policy): the choice still applies for this visit.
      }
    });
  }

  private read(): Theme {
    try {
      const stored = localStorage.getItem(STORAGE_KEY);
      return stored === 'light' || stored === 'dark' ? stored : 'system';
    } catch {
      return 'system';
    }
  }
}
```
An `effect` is the right tool here: it writes **outside** Angular (the `data-theme` attribute and storage). The theme is a preference, not a secret, so `localStorage` is acceptable (lesson 08 is about tokens, where it is not). The service touches `localStorage` directly, which does not exist on a server: lesson 04 shows how to guard that.

**File: `src/libs/design-system/src/theme-switcher.ts`**
```ts
import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { Theme, ThemeService } from './theme.service';

@Component({
  selector: 'ds-theme-switcher',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <fieldset>
      <legend>Theme</legend>
      @for (option of options; track option.value) {
        <label>
          <input
            type="radio"
            name="ds-theme"
            [value]="option.value"
            [checked]="themes.theme() === option.value"
            (change)="themes.theme.set(option.value)"
          />
          {{ option.label }}
        </label>
      }
    </fieldset>
  `,
  styles: `
    fieldset {
      display: inline-flex;
      gap: var(--ds-space-4);
      border: 1px solid var(--ds-color-border);
      border-radius: var(--ds-radius-2);
    }

    label {
      display: inline-flex;
      align-items: center;
      gap: var(--ds-space-2);
      min-block-size: var(--ds-size-target);
    }
  `
})
export class DsThemeSwitcher {
  protected readonly themes = inject(ThemeService);
  protected readonly options: readonly { value: Theme; label: string }[] = [
    { value: 'system', label: 'System' },
    { value: 'light', label: 'Light' },
    { value: 'dark', label: 'Dark' }
  ];
}
```
Native radio buttons in a `fieldset` with a `legend` give you the arrow-key behaviour and the group name for free.

**File: `src/libs/design-system/src/index.ts`**
```ts
export { DsBadge } from './badge';
export type { BadgeTone } from './badge';
export { DsButton } from './button';
export type { ButtonVariant } from './button';
export { DsCard } from './card';
export { ThemeService } from './theme.service';
export type { Theme } from './theme.service';
export { DsThemeSwitcher } from './theme-switcher';
```
This is the public API. The token **names** are part of it too: renaming `--ds-color-accent` breaks every consumer exactly as renaming a function does.

### Step 6. The gallery (the app)
**File: `src/app/app.ts`**
```ts
import { ChangeDetectionStrategy, Component } from '@angular/core';
import { DsBadge, DsButton, DsCard, DsThemeSwitcher } from '@acme/ds';

@Component({
  selector: 'app-root',
  imports: [DsBadge, DsButton, DsCard, DsThemeSwitcher],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './app.html'
})
export class App {}
```

**File: `src/app/app.html`**
```html
<main>
  <h1>Design system gallery</h1>
  <ds-theme-switcher />

  <ds-card heading="Buttons">
    <div class="row">
      <button dsButton type="button">Primary</button>
      <button dsButton variant="secondary" type="button">Secondary</button>
      <button dsButton variant="danger" type="button">Delete</button>
      <button dsButton type="button" disabled>Disabled</button>
    </div>
  </ds-card>

  <ds-card heading="Badges">
    <div class="row">
      <ds-badge>Info</ds-badge>
      <ds-badge tone="success">Done</ds-badge>
      <ds-badge tone="warning">Blocked</ds-badge>
      <ds-badge tone="danger">Failed</ds-badge>
    </div>
  </ds-card>

  <ds-card heading="A card one level deeper" [level]="3">
    <p>The caller chooses the heading level so the page outline stays correct.</p>
  </ds-card>
</main>
```

**File: `src/app/app.config.ts`**
```ts
import { ApplicationConfig, provideBrowserGlobalErrorListeners } from '@angular/core';

export const appConfig: ApplicationConfig = {
  providers: [provideBrowserGlobalErrorListeners()]
};
```
`src/main.ts`, `src/libs/...` are done; `main.ts`, `tsconfig.app.json` and `.gitignore` are the same as in lesson 01 (see the closing block).

## Run it
**Predict first:** you choose **Dark** in the switcher and reload the page. Which attribute is on `<html>` after the reload, and where did the choice come from?

```bash
npm start
```
Open http://localhost:4200/. Expected appearance (derived from the code, not seen in a browser): a heading "Design system gallery", a group "Theme" with three radio buttons, then three bordered cards: **Buttons** (a filled blue "Primary", an outlined "Secondary", a red "Delete" and a dimmed "Disabled"), **Badges** (four rounded labels, blue "Info", green "Done", brown/amber "Blocked", red "Failed") and a card whose heading is one level smaller. Pressing Tab moves a thick outline across the three enabled buttons and the radio group. Choosing **Dark** switches the page to the dark palette at once; after a reload `<html data-theme="dark">` is set again from `localStorage` key `ds-theme` (a brief flash of the system theme before the app starts is possible, see "Failure modes"). With **System**, switching your operating system between light and dark changes the page without any JavaScript.

Build check:
```bash
npm run build
```
Expected: a successful build that prints the bundle tables. The component styles are small, so the 4 kB `anyComponentStyle` budget in `angular.json` should not warn; if it does, your styles differ from the lesson.

## How it works
1. `tokens.css` is a global stylesheet. Custom properties are inherited, so every component can read `--ds-*` values without importing anything.
2. `color-scheme` tells the browser (and `light-dark()`) which scheme an element uses. The `data-theme` attribute only changes `color-scheme`; no colour is repeated.
3. A component maps tokens to its own private variables (`--_bg`), then uses them. A variant changes the two private variables, not the rules, so adding a variant is one block of CSS.
4. The inputs `variant`, `tone`, `level` are **closed unions of strings**, so a typo is a compile error (`strictTemplates`), not a silent unstyled button.
5. `ThemeService.theme` is a signal; the `effect` runs after it changes and writes the DOM attribute and storage.

**Misconception:** "dark mode means inverting colours". Dark palettes are designed separately (lighter accents on dark surfaces, as in the `*-300` primitives): inverted colours usually fail contrast. That is why each token holds a deliberate pair.

### Why this, not that (ADR 02: how do we ship tokens?)
| Option | For | Against |
|---|---|---|
| Handwritten CSS custom properties (this lesson) | Runtime theming without a rebuild; no tooling; every browser tool shows them | Names and pairs are kept honest by review only; no export to other platforms |
| Sass variables | Familiar; compile-time checks | Fixed at build time: a theme switch means shipping a second stylesheet |
| Design tokens in JSON (W3C Design Tokens format) built with a tool such as Style Dictionary | One source for web, iOS and Android; designers' tools can export it; generates the CSS | A build step and a generated file to review; one more thing to upgrade |
| A third-party kit (Angular Material, PrimeNG) | Large, tested, accessible component set | You take its look, its upgrade cadence and its bundle; brand changes are bounded by its theming API |
**Decision:** handwritten custom properties now; move to a JSON token source the day a second platform (the Flutter and Kotlin tracks) needs the same colours.

### Component API rules (the contract)
1. Prefer a native element and style it (`button[dsButton]`) over re-implementing it.
2. Every colour pair must come from one token pair, and every pair has a measured contrast.
3. Meaning is never carried by colour alone (the badge needs words).
4. Anything the component cannot know (heading level, accessible name) is an input the caller must provide; use `input.required` when there is no sensible default.
5. New inputs and new optional tokens are **minor** changes; renaming or removing a token, input or selector is **major**; a visual change that moves layout is also treated as major.

## When not to use this
- One small app with one team: keep the tokens file and two components inside the app; a library with a versioning policy is overhead until a second consumer exists.
- When the business already licenses a design system with web components or a complete Angular kit: adopt it and spend your effort on a thin wrapper layer instead.
- Do not build a rich component (date picker, data grid, combobox) yourself unless you can afford the accessibility testing: these are the hardest controls to make accessible.

## Failure modes to review
| Failure | What it looks like | Guard |
|---|---|---|
| Hard-coded values | `color: #0b5cad` in an app file; dark mode misses it | Search for hex colours and `px` colours outside `tokens.css` in review or CI (Measurements) |
| Token explosion | 300 tokens, half unused, two names for one thing | Delete unused tokens when a major release allows; every token has an owner and a use |
| Flash of the wrong theme | A user who chose Dark sees the light page for a moment before JavaScript runs | Default to `system` (CSS only); for an explicit override store a cookie the server can read, or accept the flash. An inline script would need a CSP hash (lesson 08) |
| `light-dark()` unsupported | Colours missing in an old browser | Provide fallbacks in a `@supports not (color: light-dark(red, blue))` block, or raise the support policy |
| Global CSS leaking in | An app rule `button { ... }` restyles library buttons | Library styles use emulated encapsulation and `:host`; ban element selectors in app global CSS beyond a reset |
| A breaking change in a patch | A consumer's layout shifts after `npm update` | The change policy above; a changelog entry per release; the gallery as the visual contract |
| Accessible by accident | The library is accessible only because one component was tested | Keep the keyboard, screen reader and zoom checks of lesson 05 per component |

## Measurements to take
1. **Contrast of every foreground and background token pair**, light and dark, with a contrast checker; record the ratio next to the token. Normal text needs at least 4.5:1, large text and UI component boundaries at least 3:1 (WCAG 2.2, 1.4.3 and 1.4.11). The palette is a teaching example whose ratios were not measured with a tool: confirm every pair yourself before you reuse a colour.
2. **Token coverage:** how many colour literals (`#` hex, `rgb(`) exist outside `tokens.css` in your app? Track the number per release.
3. **Adoption:** how many screens use the library components versus local copies.
4. **Cost:** the size of the CSS and JavaScript the library adds to the initial bundle (read from the build tables).
5. **Support load:** how many issues per month the consuming teams file, and how long they stay open.

## Production checklist
- [ ] Tokens are documented (name, meaning, tier, owner) and every component reads only tier 2 tokens.
- [ ] Every foreground/background pair has a recorded contrast ratio for both schemes.
- [ ] Focus is visible on every interactive component, in light, dark and forced-colours modes.
- [ ] Targets are at least 24 by 24 CSS pixels (this system uses 44).
- [ ] Motion respects `prefers-reduced-motion`.
- [ ] The public API (inputs, selectors, token names) is versioned with SemVer and has a deprecation policy (lesson 09).
- [ ] The gallery shows every variant and state, and is reviewed in every release.

## Try it
Starter file: `exercise/starter/src/libs/design-system/src/badge.ts` (copy it over the project file). Without the source pack, edit your own `badge.ts` so that it differs from Step 5 in exactly these two places (everything else stays):

**File: `exercise/starter/src/libs/design-system/src/badge.ts` (the two changed regions)**
```ts
// TODO 1: add 'warning' to the union (the gallery already uses it, so the build reports an error until you do).
export type BadgeTone = 'info' | 'success' | 'danger';
```
```css
    /* TODO 2: add a rule for data-tone='warning' that uses --ds-tone-warning-bg and --ds-tone-warning-fg. */
```
(The second block replaces the whole `:host([data-tone='warning']) { ... }` rule between the `success` and `danger` rules, inside the `styles` template string.) The gallery already shows a `warning` badge, so the build fails until you finish.
1. **Guided:** complete the two TODOs: add `'warning'` to `BadgeTone` and add the CSS rule for it using the existing warning tokens. Predict the compiler message before you run `npm run build` with the starter (the typical wording is that `"warning"` is not assignable to the type `BadgeTone`).
2. **Change:** add a semantic token `--ds-color-surface-raised` (one lighter step in light, one lighter step in dark) to `tokens.css`, and make `DsCard` use it. Which tier does it belong to, and which primitives would you reuse?
3. **Stretch (optional):** a team asks for a "high contrast" theme. Sketch (do not code) how you would add `data-theme='contrast'` using only tokens, and say which part of the system needs a new major version, if any.

<details><summary>Solution</summary>

Rung 1: the finished file is `exercise/solution/src/libs/design-system/src/badge.ts`, identical to the one in Step 5 (union with `'warning'` and the `:host([data-tone='warning'])` block).

**File: `exercise/solution/src/libs/design-system/src/badge.ts`**
```ts
import { ChangeDetectionStrategy, Component, input } from '@angular/core';

export type BadgeTone = 'info' | 'success' | 'warning' | 'danger';

// The tone adds colour; the words inside the badge carry the meaning. Never use a badge with only a colour.
@Component({
  selector: 'ds-badge',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { '[attr.data-tone]': 'tone()' },
  template: '<ng-content />',
  styles: `
    :host {
      --_bg: var(--ds-tone-info-bg);
      --_fg: var(--ds-tone-info-fg);
      display: inline-block;
      padding: var(--ds-space-1) var(--ds-space-3);
      border: 1px solid transparent;
      border-radius: var(--ds-radius-2);
      background: var(--_bg);
      color: var(--_fg);
      font-size: 0.875rem;
      font-weight: 600;
    }

    :host([data-tone='success']) {
      --_bg: var(--ds-tone-success-bg);
      --_fg: var(--ds-tone-success-fg);
    }

    :host([data-tone='warning']) {
      --_bg: var(--ds-tone-warning-bg);
      --_fg: var(--ds-tone-warning-fg);
    }

    :host([data-tone='danger']) {
      --_bg: var(--ds-tone-danger-bg);
      --_fg: var(--ds-tone-danger-fg);
    }
  `
})
export class DsBadge {
  readonly tone = input<BadgeTone>('info');
}
```
Rung 2: it is a tier 2 (semantic) token: `--ds-color-surface-raised: light-dark(var(--ds-white), #2a2f37);` is one possible answer (`#2a2f37` is a new primitive you would add to tier 1 as `--ds-gray-800`). Rung 3: a `:root[data-theme='contrast']` block that re-points the semantic tokens at maximum-contrast primitives; no component changes, so adding a theme is a minor release, while changing the **meaning** of an existing token would be a major one.

</details>

## Check yourself
1. Why do components read tier 2 tokens and not the palette primitives? <details><summary>Answer</summary>So a rebrand or a new theme changes the mapping in one place; components stay untouched.</details>
2. What does `color-scheme: light dark` plus `light-dark()` replace? <details><summary>Answer</summary>A second copy of every colour inside a `@media (prefers-color-scheme: dark)` block; the browser setting picks the value.</details>
3. Why is the heading level of `ds-card` an input? <details><summary>Answer</summary>The component cannot know where it sits in the page outline; the wrong level breaks screen reader navigation by headings.</details>
4. Find the bug: a badge shows only a red dot labelled by CSS. Which rule is broken? <details><summary>Answer</summary>"Meaning is never carried by colour alone" (WCAG 1.4.1 Use of Color).</details>
5. Is adding a new optional token to the system a major or a minor change? <details><summary>Answer</summary>Minor. Renaming or removing a token is major.</details>

## Common mistakes
| Symptom or error text | Cause | Fix |
|---|---|---|
| The page is white and unstyled, the components are present | `tokens.css` is not in the `styles` array of `angular.json`, or the path is wrong | Check the first `styles` entry and restart `npm start` (the CLI reads `angular.json` at start) |
| The buttons look like plain browser buttons and no error is printed | `DsButton` is missing from the `imports` of the component that uses `dsButton`: `variant="secondary"` is then just an HTML attribute. Writing the binding `[variant]="'secondary'"` instead would print a typical `Can't bind to 'variant' since it isn't a known property of 'button'` error | Add `DsButton` to the `imports` array |
| Typical message: `Type '"warning"' is not assignable to type 'BadgeTone'` | You are using the exercise starter and have not added the tone yet | Complete the first TODO |
| Dark mode changes nothing | The page sets its own colours (a hard-coded hex) or `data-theme` was removed by another script | Replace the literal with a token; inspect `<html>` |
| Colours look wrong only in one browser | Browser without `light-dark()` | See the fallback in "Failure modes" |
| Radio buttons are not selected after reload | `localStorage` is blocked, so `read()` returns `system` | Expected: the choice then lasts only for the visit |

## Best practice
Keep the visual language in tokens, make accessibility part of every component's API, and treat the library's inputs, selectors and token names as a versioned contract. Source: W3C, WCAG 2.2 https://www.w3.org/TR/WCAG22/ and MDN, `light-dark()` https://developer.mozilla.org/en-US/docs/Web/CSS/color_value/light-dark

## Going further
- W3C Design Tokens Community Group format: https://www.designtokens.org/ (read before choosing a token tool).
- Angular CDK overlay and a11y packages for the hard components: https://material.angular.dev/cdk/categories
- Publishing the folder as a real package (ng-packagr) is the natural next step once a second app consumes it; see https://angular.dev/tools/libraries

## Summary
- You built a token-driven component library with three tiers and one set of theme tokens.
- You offered light, dark and system themes without duplicating the palette.
- You wrote component APIs that keep accessibility in the contract, and a change policy that makes them safe to upgrade.

## Next lesson
03. Performance: zoneless change detection, `OnPush`, `@defer`, bundle budgets and Core Web Vitals measured from real users.

<details>
<summary>Files that are the same as in lesson 01 (listed so this page is complete)</summary>

**File: `.gitignore`**
```
node_modules/
dist/
.angular/
.env
*.log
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

**File: `src/main.ts`**
```ts
import { bootstrapApplication } from '@angular/platform-browser';
import { appConfig } from './app/app.config';
import { App } from './app/app';

bootstrapApplication(App, appConfig)
  .catch((err) => console.error(err));
```

</details>

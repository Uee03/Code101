# Web: HTML, CSS, JavaScript and TypeScript cheat sheet

> **Written for:** Node 26.13.1, npm 11.20.0, TypeScript 7.0.2 (exact `package.json` dependency, never global). Level 201: Vite 8.3.8, Vitest 5.1.1, jsdom 31.0.1. Browsers: current Edge, Chrome, Firefox. Official docs: [MDN Web Docs](https://developer.mozilla.org/), [web.dev Learn](https://web.dev/learn/), [TypeScript handbook](https://www.typescriptlang.org/docs/handbook/), [tsconfig reference](https://www.typescriptlang.org/tsconfig/), [Vite](https://vite.dev/guide/).

## HTML that means something

| Need | Element |
|------|---------|
| Page skeleton | `<!doctype html>`, `<html lang="en">`, `<meta charset="utf-8">`, `<meta name="viewport" content="width=device-width, initial-scale=1">` |
| Structure | `<header>`, `<nav>`, `<main>` (one), `<section>`, `<article>`, `<footer>` |
| Text / list / link / image | `<h1>`..`<h6>`, `<p>`, `<ul><li>`, `<a href>`, `<img src alt="">` (always `alt`) |
| Form | `<label for="x">` + `<input id="x" name="x" type="email" required>`, `<button type="submit">` |

## CSS

```css
:root { --accent: #0b5fff; }                         /* custom property */
.card { padding: 1rem; border: 1px solid #ccc; }     /* box: content + padding + border + margin */
* { box-sizing: border-box; }

.row  { display: flex; gap: 1rem; justify-content: space-between; align-items: center; }
.grid { display: grid; grid-template-columns: repeat(auto-fit, minmax(16rem, 1fr)); gap: 1rem; }
@media (min-width: 40rem) { .nav { flex-direction: row; } }          /* mobile first */
```

Specificity order: inline style, then `#id`, then `.class`, then element; later rules win ties. Use `rem` for type and spacing; keep colour contrast readable and focus outlines visible.

## JavaScript and the DOM

```js
const btn = document.querySelector("#add");
btn.addEventListener("click", (event) => { event.preventDefault(); list.append(li); });
li.textContent = userText;            // text, not HTML: safe
const res = await fetch("/api/tasks", { headers: { Accept: "application/json" } });
if (!res.ok) throw new Error(`HTTP ${res.status}`);        // fetch does not throw on 404/500
const tasks = await res.json();
localStorage.setItem("draft", JSON.stringify(tasks));      // never store tokens or secrets here
```

## TypeScript

```ts
type Status = "todo" | "done";                          // union of literals
interface Task { id: number; title: string; due?: Date; status: Status }

function pick<T, K extends keyof T>(obj: T, key: K): T[K] { return obj[key]; }   // generics

const el = document.querySelector<HTMLInputElement>("#title");
if (el === null) throw new Error("missing #title");        // narrowing: after this, el is not null
```

| I want to | Command |
|-----------|---------|
| Type check only | `npx tsc --noEmit` |
| Build with project references | `npx tsc --build` |
| Install exactly what the lockfile says | `npm install` (creates `package-lock.json`) |
| Run / build a Vite app (201) | `npm run dev` / `npm run build` |

## Common mistakes

> - **Using `innerHTML` with user text** opens an XSS hole; use `textContent`.
> - **`fetch` "succeeds" on a 404**: check `res.ok` yourself.
> - **Forgetting `alt` or a `<label>`**: screen-reader users lose the meaning; every input needs a label.
> - **`'tsc' is not recognized`**: TypeScript is a project dependency; run `npx tsc` after `npm install`.
> - **Deleting `node_modules` then running a script**: run `npm install` again.

**Learn it:** [First HTML page](../../tutorials/web/101-zero-to-hero/phase-1-html-and-css/01-first-html-page.md), [Forms and semantic HTML](../../tutorials/web/101-zero-to-hero/phase-1-html-and-css/03-forms-and-semantic-html.md), [Flexbox](../../tutorials/web/101-zero-to-hero/phase-2-layout-and-javascript/06-flexbox.md), [Grid and responsive design](../../tutorials/web/101-zero-to-hero/phase-2-layout-and-javascript/07-grid-and-responsive-design.md), [DOM and events](../../tutorials/web/101-zero-to-hero/phase-3-typescript-and-project/09-dom-and-events.md), [TypeScript first steps](../../tutorials/web/101-zero-to-hero/phase-3-typescript-and-project/10-typescript-first-steps.md), [Unions and narrowing](../../tutorials/web/201-hero-to-super-hero/phase-2-typescript-in-depth/04-unions-narrowing-utility-types.md), [Fetching data](../../tutorials/web/201-hero-to-super-hero/phase-3-app-patterns/07-fetching-data.md), [Web security basics](../../tutorials/web/201-hero-to-super-hero/phase-4-quality-and-ship/10-web-security-basics.md). Terms: [Web glossary](../../tutorials/web/GLOSSARY.md).

# Web Foundations 201, Phase 1: Modern CSS

Source pack for lessons 01 to 03.

| Folder | Lesson | You build |
|---|---|---|
| `01-custom-properties-and-theming` | Custom properties and theming | A light and dark "Theme lab" page with tokens, `light-dark()`, a per-card override and a saved theme toggle |
| `02-modern-layout` | Modern layout | One product component that changes layout by container width, fluid `clamp()` sizes and left-to-right plus right-to-left notes with logical properties |
| `03-css-architecture-and-animation` | CSS architecture and animation | A layered, BEM-named stylesheet with buttons, toasts, transitions and reduced-motion handling |

## Inside each lesson folder
| Folder or file | What it is |
|---|---|
| `code/` | Finished files, identical to the listings in the lesson. Open `code/index.html` in a browser. |
| `exercise/starter/` | **Overlay files** for the Try it exercise: here a single `exercise.css` with TODO comments. |
| `exercise/solution/` | The completed overlay file. Try the exercise before you open it. |
| `assets/` | Only in the built zip `packs/web.zip`: the CC0 icons the lesson uses (lesson 01: `weather/sun` and `weather/moon`) and the license file. |

**How the exercise overlay works.** Copy your finished lesson folder (or `code/`) to a new folder, for example `lesson01-try`, and put the starter file *into that copy*, next to `index.html`. Then link it after `styles.css` in `index.html` as the lesson says. Do not edit `code/` itself.

## Where to get the optional files
Every file and every starter is shown in the lesson, so the pack is optional. Visit https://github.com/Uee03/Code101 and choose **Code > Download ZIP**, then open `source/web/201-hero-to-super-hero/phase-1-modern-css/`. Or run `git clone https://github.com/Uee03/Code101.git` if Git is installed. The prebuilt project zip is `packs/web.zip`; this pack is the folder `web/201-hero-to-super-hero/phase-1-modern-css/` inside it.

## Needs
- A current Edge, Chrome, Firefox or Safari. `light-dark()`, container queries and cascade layers need current versions of these browsers; check the MDN compatibility tables if yours is older.
- VS Code and the **Live Server** extension (`ritwickdey.LiveServer`) from Web 101 lessons 01 and 03. No Node, no terminal and no other server are needed in this phase.

## How to run
In VS Code open the folder (`code/` or your copy), right-click `index.html` in the Explorer and choose **Open with Live Server**; the browser opens an address such as `http://127.0.0.1:5500/index.html`. Stop the server by clicking **Port: 5500** in the status bar.

## Time planning
Lessons 01 and 02 take about 45 minutes each, lesson 03 about 50 minutes.

Next: Phase 2, TypeScript in depth (lessons 04 to 06).

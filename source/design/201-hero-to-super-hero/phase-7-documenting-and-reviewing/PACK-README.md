# Software Design 201: phase 7 - documenting and reviewing

Keep architecture documentation in the repository (arc42, docs as code), state quality as scenarios and risks, and assemble a complete architecture package.

## Prerequisites
Design 201 phases 5 and 6 (lesson 13 has the "What to install" table: VS Code with its built-in Markdown preview; lesson 15 adds the extension `hediet.vscode-drawio`). No compiler, server or Docker is required.

## Open the pack
1. Windows: right-click the ZIP and choose **Extract All**. macOS: double-click the ZIP. Linux: use the file manager's **Extract** action.
2. Each numbered lesson folder has `code/` (finished files), `exercise/starter/` and `exercise/solution/`. `verify.json` holds empty steps, so nothing runs.
3. Lesson 22 copies files from your own lesson folders (`~/code101/design201/lesson13`, `lesson15`, `lesson16`, `lesson19`, `lesson20`, `lesson21`) into one `package` folder; keep them until you finish it, or take the finished files from `code/` of those lessons.
4. For practice, create `201-lessonNN-try` inside your lesson folder and copy the **files** of the starter into it (not the `starter` folder itself).
5. `.mmd` files are raw Mermaid; `diagram-sources.md` repeats them inside fences for Markdown previews.

## Lessons
- **20. arc42 and architecture documentation as code** - `20-arc42-docs-as-code/`. [Lesson](https://github.com/Uee03/Code101/blob/main/tutorials/design/201-hero-to-super-hero/phase-7-documenting-and-reviewing/20-arc42-docs-as-code.md).
- **21. Quality scenarios and risk analysis (ATAM-lite)** - `21-quality-scenarios-and-risks/`. [Lesson](https://github.com/Uee03/Code101/blob/main/tutorials/design/201-hero-to-super-hero/phase-7-documenting-and-reviewing/21-quality-scenarios-and-risks.md).
- **22. Project: an architecture package for a system** - `22-project-architecture-package/`. [Lesson](https://github.com/Uee03/Code101/blob/main/tutorials/design/201-hero-to-super-hero/phase-7-documenting-and-reviewing/22-project-architecture-package.md).

## Honesty notes
Likelihood and impact ratings in the risk register are judgements for discussion, not measurements. The Community Library is an invented system; its facts are marked as invented.

## Verification scope
Static check only: lesson text against source files and `verify.json` parsing.

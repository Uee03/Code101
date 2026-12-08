# Software Design 201: phase 5 - diagram depth

Draw real flows (sequence), stored data and data movement (ER and data-flow), and where things run (deployment in draw.io).

## Prerequisites
Design 101, especially lessons 05 to 07. VS Code with its built-in Markdown preview (installed and checked in lesson 13, "What to install"); lesson 15 also needs the extension `hediet.vscode-drawio`. No compiler, server, database or Docker is required.

## Open the pack
1. Windows: right-click the ZIP and choose **Extract All**. macOS: double-click the ZIP. Linux: use the file manager's **Extract** action. Do not work inside the compressed archive.
2. Open this extracted phase folder and find the numbered lesson folder. `code/` holds the finished diagram and document files, `exercise/starter/` the guided practice and `exercise/solution/` one answer. The empty steps in `verify.json` mean nothing is executed.
3. Your own work folders are `~/code101/design201/lesson13`, `lesson14` and `lesson15` (each lesson creates its folder); type the files from the lesson, or copy the finished files only to compare. For practice, create `201-lessonNN-try` inside your lesson folder and copy the **files** of the starter into it (not the `starter` folder itself).
4. `.mmd` files are raw Mermaid. `diagram-sources.md` repeats them inside Mermaid fences so a Markdown preview (VS Code's built-in preview) can draw them; keep both in step when you edit. Paste one raw `.mmd` file at a time into https://mermaid.live/ for a browser preview, and never paste confidential diagrams into a hosted editor.
5. `.drawio` files open in VS Code with the draw.io extension (right-click the tab > **Reopen Editor With...** > the entry containing **draw.io**) or in https://app.diagrams.net/ (choose **Device** for storage).

## Lessons
- **13. Sequence diagrams for real flows** - `13-sequence-diagrams-real-flows/`. [Lesson](https://github.com/Uee03/Code101/blob/main/tutorials/design/201-hero-to-super-hero/phase-5-diagram-depth/13-sequence-diagrams-real-flows.md).
- **14. ER and data-flow diagrams** - `14-er-and-data-flow-diagrams/`. [Lesson](https://github.com/Uee03/Code101/blob/main/tutorials/design/201-hero-to-super-hero/phase-5-diagram-depth/14-er-and-data-flow-diagrams.md).
- **15. Deployment and network diagrams in draw.io** - `15-deployment-and-network-diagrams/`. [Lesson](https://github.com/Uee03/Code101/blob/main/tutorials/design/201-hero-to-super-hero/phase-5-diagram-depth/15-deployment-and-network-diagrams.md).

## Verification scope
The repository's static checker compares the Markdown source lines with the lesson text and parses `verify.json`. It does not parse Mermaid or draw.io XML.

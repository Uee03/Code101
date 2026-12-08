# Software Design 301: phase 6 - evolution

Decide between a monolith, a modular monolith and services and migrate safely, estimate cost and capacity without inventing numbers, and review the platform and P07 designs in writing.

## Prerequisites and tools
Design 301 phases 4 and 5. No compiler, server or Docker is required. You need VS Code (https://code.visualstudio.com/download; check `code --version`) and, for Diagram 1 of lesson 17, its extension `hediet.vscode-drawio` (`code --install-extension hediet.vscode-drawio`; check `code --list-extensions`). The designs reviewed in lesson 19 are documents; none of their implementations was run or tested for this level.

## Open the pack
1. Windows: right-click the ZIP and choose **Extract All**, then **Extract**. macOS: double-click the ZIP. Linux: use the file manager's **Extract** action.
2. Each numbered lesson folder has `code/` (finished files), `exercise/starter/` and `exercise/solution/`. `verify.json` holds empty steps, so nothing runs.
3. Work in your own folder `~/code101/design301/lessonNN` (the lesson gives the commands that create it). For practice, create the file shown in the lesson's Try it section in `lessonNN/try`; the starter and solution files in this pack hold the same text.
4. Lesson 19 cites `capstones/platform/TDD.md` and `capstones/_practice/P07-event-driven-order-processing/TDD.md`; keep the repository open beside it.
5. `.mmd` files are raw Mermaid; `diagram-sources.md` repeats them inside fences so that the VS Code Markdown preview (Ctrl+Shift+V, macOS Cmd+Shift+V) draws them. The structure diagram of lesson 17 is a `.drawio` file in `tutorials/design/diagrams/` of the repository.

## Lessons
- **17. Monolith, modular monolith and microservices** - `17-monolith-to-microservices/`. [Lesson](https://github.com/Uee03/Code101/blob/main/tutorials/design/301-super-hero-to-legendary/phase-6-evolution/17-monolith-to-microservices.md).
- **18. Cost, capacity and performance modelling** - `18-cost-capacity-performance/`. [Lesson](https://github.com/Uee03/Code101/blob/main/tutorials/design/301-super-hero-to-legendary/phase-6-evolution/18-cost-capacity-performance.md).
- **19. Capstone review** - `19-capstone-review/`. [Lesson](https://github.com/Uee03/Code101/blob/main/tutorials/design/301-super-hero-to-legendary/phase-6-evolution/19-capstone-review.md).

## Notes
The worked arithmetic in lesson 18 uses only numbers stated in the platform and P07 documents. The example reviews are course examples written from the documents' text; they are not an audit of any running system.

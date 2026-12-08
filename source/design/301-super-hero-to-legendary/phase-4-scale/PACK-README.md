# Software Design 301: phase 4 - scale

Scale from one server to many, choose consistency per operation, and design events, the outbox and sagas.

## Prerequisites and tools
Design 201 finished. No compiler, server, broker, database or Docker is required. You need VS Code (https://code.visualstudio.com/download; check `code --version`) and, for Diagram 1 of lesson 11, its extension `hediet.vscode-drawio` (`code --install-extension hediet.vscode-drawio`; check `code --list-extensions`). The lessons contain no performance numbers except figures quoted from the platform and P07 design documents.

## Open the pack
1. Windows: right-click the ZIP and choose **Extract All**, then **Extract**. macOS: double-click the ZIP. Linux: use the file manager's **Extract** action.
2. Each numbered lesson folder has `code/` (finished files), `exercise/starter/` and `exercise/solution/`. `verify.json` holds empty steps, so nothing runs.
3. Work in your own folder `~/code101/design301/lessonNN` (the lesson gives the commands that create it). For practice, create the file shown in the lesson's Try it section in `lessonNN/try`; the starter and solution files in this pack hold the same text.
4. Lesson 13 refers to `capstones/_practice/P07-event-driven-order-processing/TDD.md`; keep the repository open beside it.
5. `.mmd` files are raw Mermaid; `diagram-sources.md` repeats them inside fences so that the VS Code Markdown preview (Ctrl+Shift+V, macOS Cmd+Shift+V) draws them. The structure diagram of lesson 11 is a `.drawio` file in `tutorials/design/diagrams/` of the repository.

## Lessons
- **11. Scaling from one server to millions** - `11-scaling-to-millions/`. [Lesson](https://github.com/Uee03/Code101/blob/main/tutorials/design/301-super-hero-to-legendary/phase-4-scale/11-scaling-to-millions.md).
- **12. Consistency, availability and the CAP and PACELC trade-offs** - `12-consistency-cap-pacelc/`. [Lesson](https://github.com/Uee03/Code101/blob/main/tutorials/design/301-super-hero-to-legendary/phase-4-scale/12-consistency-cap-pacelc.md).
- **13. Event-driven architecture, outbox and saga at design level** - `13-events-outbox-saga/`. [Lesson](https://github.com/Uee03/Code101/blob/main/tutorials/design/301-super-hero-to-legendary/phase-4-scale/13-events-outbox-saga.md).

## Notes
Scaled designs, replicas, caches, gateways and brokers are proposals, not parts of the platform. Ratings and thresholds are chosen from measurements, never invented.

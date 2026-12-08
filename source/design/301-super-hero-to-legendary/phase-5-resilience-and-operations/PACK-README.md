# Software Design 301: phase 5 - resilience and operations

Design for failure (timeouts, retries, bulkheads, degradation), see the system (golden signals, SLOs, error budgets) and secure it (zero trust, STRIDE, secrets, tenant isolation).

## Prerequisites and tools
Design 301 phase 4. No compiler, server, broker, database or Docker is required. You need VS Code (https://code.visualstudio.com/download; check `code --version`) and, for Diagrams 1 of lessons 15 and 16, its extension `hediet.vscode-drawio` (`code --install-extension hediet.vscode-drawio`; check `code --list-extensions`). No timeout, retry count, SLO target or capacity figure is given: each comes from your own measurements.

## Open the pack
1. Windows: right-click the ZIP and choose **Extract All**, then **Extract**. macOS: double-click the ZIP. Linux: use the file manager's **Extract** action.
2. Each numbered lesson folder has `code/` (finished files), `exercise/starter/` and `exercise/solution/`. `verify.json` holds empty steps, so nothing runs.
3. Work in your own folder `~/code101/design301/lessonNN` (the lesson gives the commands that create it). For practice, create the file shown in the lesson's Try it section in `lessonNN/try`; the starter and solution files in this pack hold the same text.
4. Lesson 16 refers to the platform TDD section 7; keep the repository open beside it.
5. `.mmd` files are raw Mermaid; `diagram-sources.md` repeats them inside fences so that the VS Code Markdown preview (Ctrl+Shift+V, macOS Cmd+Shift+V) draws them. The structure diagrams of lessons 15 and 16 are `.drawio` files in `tutorials/design/diagrams/` of the repository.

## Lessons
- **14. Failure modes, timeouts, retries, bulkheads and graceful degradation** - `14-failure-modes-resilience/`. [Lesson](https://github.com/Uee03/Code101/blob/main/tutorials/design/301-super-hero-to-legendary/phase-5-resilience-and-operations/14-failure-modes-resilience.md).
- **15. Observability and SLOs** - `15-observability-slos/`. [Lesson](https://github.com/Uee03/Code101/blob/main/tutorials/design/301-super-hero-to-legendary/phase-5-resilience-and-operations/15-observability-slos.md).
- **16. Security architecture** - `16-security-architecture/`. [Lesson](https://github.com/Uee03/Code101/blob/main/tutorials/design/301-super-hero-to-legendary/phase-5-resilience-and-operations/16-security-architecture.md).

## Notes
The illustrative error-budget arithmetic in lesson 15 is arithmetic, not a target. The security lessons teach design; they do not certify any system as secure. Use only fake credentials in practice.

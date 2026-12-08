# Software Design 201: phase 6 - design choices

Choose how parts talk (REST, events, gRPC), where to cache, how to move work off the request, and where identity checks live.

## Prerequisites
Design 201 phase 5 (lesson 13 has the "What to install" table: VS Code with its built-in Markdown preview). No compiler, server, broker, database or Docker is required: the lessons are design documents, diagrams and decision records.

## Open the pack
1. Windows: right-click the ZIP and choose **Extract All**. macOS: double-click the ZIP. Linux: use the file manager's **Extract** action.
2. Each numbered lesson folder has `code/` (finished files), `exercise/starter/` (guided practice) and `exercise/solution/` (one answer). `verify.json` holds empty steps, so nothing runs.
3. Your own work folders are `~/code101/design201/lesson16` to `lesson19` (each lesson creates its folder). For practice, create `201-lessonNN-try` inside your lesson folder and copy the **file** from the starter into it (not the `starter` folder itself).
4. `.mmd` files are raw Mermaid; `diagram-sources.md` repeats them inside fences for Markdown previews. Keep both in step when you edit.

## Lessons
- **16. REST, events or gRPC: when each** - `16-rest-events-grpc/`. [Lesson](https://github.com/Uee03/Code101/blob/main/tutorials/design/201-hero-to-super-hero/phase-6-design-choices/16-rest-events-grpc.md).
- **17. Caching and CDNs** - `17-caching-and-cdns/`. [Lesson](https://github.com/Uee03/Code101/blob/main/tutorials/design/201-hero-to-super-hero/phase-6-design-choices/17-caching-and-cdns.md).
- **18. Queues, streams and async work** - `18-queues-streams-async-work/`. [Lesson](https://github.com/Uee03/Code101/blob/main/tutorials/design/201-hero-to-super-hero/phase-6-design-choices/18-queues-streams-async-work.md).
- **19. Authentication and authorisation architecture** - `19-authn-authz-architecture/`. [Lesson](https://github.com/Uee03/Code101/blob/main/tutorials/design/201-hero-to-super-hero/phase-6-design-choices/19-authn-authz-architecture.md).

## Honesty notes
Anything marked "proposal" (a gateway, a cache, an export feature, a broker) is not part of the Tasks and Teams platform. Targets come from the platform TDD or are marked "chosen from measurements". No real credentials or tokens appear anywhere.

## Verification scope
Static check only: lesson text against source files and `verify.json` parsing.

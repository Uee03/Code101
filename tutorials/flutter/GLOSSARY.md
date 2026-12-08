# Flutter glossary

## 101
- **Flutter / Dart**: the UI toolkit and its language. **SDK**: bundle of tools. **widget**: one building block of the screen. **emulator**: pretend phone. **PATH**: folders searched for commands. **terminal / command / current folder**: where you type commands. **Git**: tool Flutter uses to fetch itself. **Android SDK, command-line tools, licences**: the Android parts Flutter builds with, and the legal texts you accept with `flutter doctor --android-licenses`. **`flutter doctor`**: the installation checklist. **Gradle**: Android's build tool (slow on the first build). **USB debugging**: the phone setting that lets Flutter install apps. **VM acceleration**: the CPU feature the emulator needs.
- **hot reload / hot restart**: update the running app with changed code (`r`), or restart it (`R`).
- **variable, type, final, const, null safety, `String?`, `??`, `?.`**: Dart basics (lesson 02). **function, named and optional parameter**.
- **List, Map, Set, class, constructor, enum, closure, Future, async, await, try/catch**: lesson 03.
- **widget tree, Column, Row, Padding, SizedBox, Expanded, Card, Container, constraints**: layout (lesson 04).
- **StatelessWidget, StatefulWidget, State, setState**: lesson 05. **controller, Form, validator, ListView.builder, Dismissible, immutable, copyWith**: lesson 06.
- **Navigator, route, back stack, pop result**: lesson 07. **ThemeData, ColorScheme, seed colour, asset, SVG**: lesson 08.
- **HTTP, status code, JSON, model, factory constructor, timeout**: lesson 09. **persistence, key-value storage, `mounted`**: lesson 10.
- **semantics, TalkBack, tooltip, touch target, text scale, LayoutBuilder, adaptive layout**: lesson 11.

## 201
- **MVVM, view, view model, repository, service, DTO, domain model, feature-first, Result (sealed)**: lesson 01.
- **provider, ProviderScope, Notifier, AsyncNotifier, AsyncValue, ref.watch / read / invalidate, family, ref.mounted**: lesson 02.
- **route table, path parameter, redirect, refreshListenable, StatefulShellRoute, go vs push, deep link, open redirect**: lesson 03.
- **OpenAPI, generated client, swagger_parser, idempotency key, If-Match, merge patch, dart-define, network security config, UrlPolicy**: lesson 04.
- **RFC 9457 problem details, problem type, field error pointer, Retry-After, interceptor, retryable**: lesson 05.
- **OIDC, authorization code, PKCE (S256), public client, scope, access / refresh / id token, token rotation, single-flight refresh, Keystore, secure storage, system browser**: lesson 06.
- **local database, SQLite, drift, table class, `@DataClassName`, companion, generated code (`build_runner`), `schemaVersion`, transaction, watch stream, StreamNotifier, source of truth, offline-first**: lesson 07.
- **outbox pattern, queue row, idempotency key, sync engine, drain, in-flight recovery, migration step (`onUpgrade`), exponential backoff, jitter, park (failed / conflict), connectivity trigger, live region, DAO**: lesson 08.
- **semantics tree, `Semantics`, `MergeSemantics`, `semanticsLabel`, heading, live region, 48 dp target, 200 percent text, contrast ratio (4.5 : 1), `select`, `const`, `ListView.builder`, key, profile mode, DevTools, jank**: lesson 09.
- **JSON Merge Patch (RFC 7396), `If-Match`, 412 and 428, optimistic concurrency, merge into a queued write, conflict (keep mine / take theirs), request id, platform contract**: lesson 10.

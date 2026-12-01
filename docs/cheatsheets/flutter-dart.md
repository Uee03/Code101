# Flutter and Dart cheat sheet

> **Written for:** Flutter 3.50.1, Dart 3.14.0, Android only in 101. Packages: `material_ui` 1.11.1 (Material is a separate package since Flutter 3.50; `package:flutter/material.dart` is deprecated), `flutter_riverpod` 3.5.0, `go_router` 18.1.4, `dio` 5.11.1, `swagger_parser` 2.3.0, `json_serializable` 6.15.2, `build_runner` 2.17.1, `flutter_appauth` 13.0.0, `flutter_secure_storage` 11.2.0, `shared_preferences` 2.5.6. 201 phase 3: `drift` 2.35.4, `connectivity_plus` 7.3.2. Official docs: [docs.flutter.dev](https://docs.flutter.dev/), [dart.dev](https://dart.dev/guides), [Riverpod](https://riverpod.dev/), [go_router](https://pub.dev/packages/go_router).

## Commands

| I want to | Command |
|-----------|---------|
| Check the install | `flutter doctor` (green Flutter and Android toolchain lines), `flutter doctor --android-licenses` |
| List devices | `flutter devices` |
| New Android-only app | `flutter create --platforms=android first_app` |
| Run (hot reload `r`, restart `R`) | `flutter run` |
| Install packages | `flutter pub get` |
| Run a Dart-only file | `dart run main.dart` |
| Generate code (JSON, API client) | `dart run build_runner build` |

## Dart in one screen

```dart
String? name;                                   // nullable; String is never null
final city = name ?? 'Unknown';                 // ?? default, ?. safe call
const pi = 3.14;                                // compile-time constant

class Task {
  const Task({required this.id, required this.title, this.done = false});
  final int id; final String title; final bool done;
  Task copyWith({bool? done}) => Task(id: id, title: title, done: done ?? this.done);
}

Future<String> load() async { final r = await dio.get('/v1/tasks'); return r.data.toString(); }
final titles = tasks.where((t) => !t.done).map((t) => t.title).toList();
```

## Widgets

```dart
import 'package:material_ui/material_ui.dart';

class TaskTile extends StatelessWidget {
  const TaskTile({super.key, required this.task});
  final Task task;
  @override
  Widget build(BuildContext context) =>
      ListTile(title: Text(task.title), trailing: Icon(task.done ? Icons.check : Icons.circle_outlined));
}
```

| Need | Widget / API |
|------|--------------|
| Screen | `Scaffold(appBar: AppBar(...), body: ...)` |
| Layout | `Column`, `Row`, `Expanded`, `Padding`, `SizedBox`, `ListView.builder` |
| Local state | `StatefulWidget` + `setState(() { ... })` |
| Form | `Form` + `TextFormField(validator: ...)` |
| Theme | `ThemeData(colorScheme: ColorScheme.fromSeed(seedColor: ...))` |
| Accessibility | `Semantics`, readable contrast, tap targets |

## Riverpod and go_router (201)

```dart
class TaskList extends ConsumerWidget {
  const TaskList({super.key});
  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final tasks = ref.watch(tasksProvider);            // rebuilds when it changes
    return tasks.when(data: (d) => ListView(children: [for (final t in d) TaskTile(task: t)]),
        loading: () => const CircularProgressIndicator(), error: (e, _) => Text('$e'));
  }
}
// events: ref.read(tasksProvider.notifier).add(...)   navigation: context.go('/tasks'), context.push('/tasks/3')
```

Store tokens with `flutter_secure_storage`; sign in with `flutter_appauth` in the system browser (PKCE).

## Common mistakes

> - **`flutter doctor` shows `[✗]` on Android toolchain**: read the line, accept licences, install the command-line tools.
> - **Mutating a list and expecting a rebuild**: call `setState`, or create a new list in a provider.
> - **`ref.watch` outside `build`**: use `ref.read` in event handlers.
> - **Old `package:flutter/material.dart` import**: this course uses `package:material_ui/material_ui.dart`.
> - **Forgetting `dart run build_runner build`** after changing a generated model.

**Learn it:** [Install and first app](../../tutorials/flutter/101-zero-to-hero/phase-1-first-app/01-install-and-first-app.md), [Dart basics](../../tutorials/flutter/101-zero-to-hero/phase-1-first-app/02-dart-basics.md), [Widgets and layout](../../tutorials/flutter/101-zero-to-hero/phase-1-first-app/04-widgets-and-layout.md), [State and setState](../../tutorials/flutter/101-zero-to-hero/phase-2-building/05-state-and-setstate.md), [HTTP and JSON](../../tutorials/flutter/101-zero-to-hero/phase-3-data-and-polish/09-http-and-json.md), [State with Riverpod](../../tutorials/flutter/201-hero-to-super-hero/phase-1-architecture-and-state/02-state-with-riverpod.md), [Navigation with go_router](../../tutorials/flutter/201-hero-to-super-hero/phase-1-architecture-and-state/03-navigation-with-go-router.md), [OIDC PKCE login](../../tutorials/flutter/201-hero-to-super-hero/phase-2-network-and-auth/06-oidc-pkce-login.md). Terms: [Flutter glossary](../../tutorials/flutter/GLOSSARY.md).

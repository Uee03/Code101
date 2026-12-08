# Flutter 201, phase 3: Offline and quality

**Status: written (not run).** Lessons 07 to 10.

## Unzip and open
Windows: right-click `packs/flutter.zip`, **Extract All**. macOS: double-click. Linux: `unzip flutter.zip`. This pack is the folder `flutter/201-hero-to-super-hero/phase-3-offline-and-quality/` inside it (or the same folder in the repository). Each lesson folder has `code/` (the whole app at that point, minus the Android scaffold and minus generated files), `exercise/starter`, `exercise/solution` and `verify.json`.
Use the project from phase 1 (`flutter create --org com.code101 --project-name tasks --platforms=android tasks_app`, in `$HOME\code101\flutter201` on Windows or `~/code101/flutter201` on macOS and Linux). To start from a lesson's finished code, open a terminal in this folder (`phase-3-offline-and-quality`) and copy that lesson's `code` folder over the project. Windows (PowerShell, example for lesson 07): `Copy-Item -Recurse -Force .\07-local-database\code\* "$HOME\code101\flutter201\tasks_app\"`. macOS and Linux: `cp -R 07-local-database/code/. ~/code101/flutter201/tasks_app/`. Then, in `tasks_app`:

```text
flutter pub get
dart run swagger_parser
dart run build_runner build --delete-conflicting-outputs
flutter run --dart-define-from-file=config/dev.json
```
`lib/data/generated/`, `lib/data/local/database.g.dart` and `pubspec.lock` are created by those commands and are not in the pack. `contract/openapi.yaml` is a copy of the platform contract. Lesson 10 deletes two files of lesson 09 (`task_composer.dart` and `lib/features/tasks/view/refresh_status.dart`); its `code/` folder does not contain them, so copy it into a clean project or delete them by hand (Windows `Remove-Item lib\features\tasks\view\task_composer.dart, lib\features\tasks\view\refresh_status.dart`; macOS and Linux `rm lib/features/tasks/view/task_composer.dart lib/features/tasks/view/refresh_status.dart`).

## Prerequisites
Flutter 3.50.1 (Dart 3.14.0), Android toolchain. New packages: drift 2.35.4, drift_flutter 0.3.1, drift_dev 2.35.3 (dev), connectivity_plus 7.3.2 (lesson 08). Running against the API needs the platform and one backend (port 8000, Keycloak 8180): follow `capstones/mobile-flutter/tutorials/phase-5-ship/05-build-run-ship.md`, section "Start a disposable backend session", and its cleanup. Emulator: `adb reverse tcp:8180 tcp:8180`. Lesson 07 changes the database layout only by creating it (schemaVersion 1); lessons 08 and 10 raise it to 2 and 3, so an app installed from an earlier lesson of this phase upgrades in place; uninstall it first if anything looks wrong.

## Lessons
07 A local database. 08 Offline cache and a sync queue. 09 Accessibility and performance basics. 10 Project: a task app against the platform contract.

# Version and design notes

Where this page departs from the [TDD](TDD.md), and the version facts you need while reading the chapters.

## Version pins
- Tools: Flutter 3.50.1 (bundles Dart 3.14.0), Android Gradle Plugin 9.3.1, Gradle 9.5.0, Android SDK platform 36, build-tools 36.0.0, NDK 28.2.13676358, Java 17 bytecode (Android Studio's bundled JBR runs Gradle).
- Packages: the exact versions are in `pubspec.yaml` (shown in full in chapter 01) and listed in the generated [REQUIREMENTS.md](REQUIREMENTS.md). Every package page has the form `https://pub.dev/packages/<name>/versions/<version>`; all pins were checked on pub.dev on 2026-11-23.
- Flutter 3.50.1 extracted its Material library: import `package:material_ui/material_ui.dart` with the direct pin `material_ui: 1.11.1`. Background: https://docs.flutter.dev/ui/widgets/material and https://docs.flutter.dev/release/breaking-changes/material-ui-and-cupertino-ui.
- All package pins are present from phase 1, so the lockfile and the plugin/Android compatibility are visible immediately, even though features arrive in later phases.
- build_runner 2.17.1 rejects `--delete-conflicting-outputs`; use `dart run build_runner build`.
- Flutter Doctor accepting an Android SDK is not enough: SDK 37.2 alone lacks what Flutter needs. Install platform 36, build-tools 36.0.0 and NDK 28.2.13676358 (README, "What to install"); plugins may also pull platform 35 and CMake.

## API choices and deviations from the TDD
- **Token refresh across isolates.** `path_provider` 2.1.6 is a direct dependency for a token-free file lock. A shared `Future` serializes refresh inside one isolate; the file lock serializes foreground and WorkManager token rotation. Secure storage is read again inside the lock, and the rotated blob is written before it is used.
- **Unreachable issuer versus rejection.** An unreachable issuer keeps cached screens usable; `invalid_grant` and equivalent authorization failures route to Login and keep the queue. This keeps the offline cold start consistent with refresh behaviour.
- **Generator.** swagger_parser 2.3.0 uses the nested `generation` configuration. Dio-only clients use json_serializable parts. `TaskUpdate` cannot express explicit-null merge-patch fields, so `ApiService` owns one raw Dio PATCH; generated files are never edited.
- **SQLite baseline.** The tables of TDD section 5 plus `payload_json` columns (every response field is kept), `cached_pages` (list membership and cursors) and `sync_leases` (one drain at a time across isolates). These are internal cache details, not a platform change.
- **Domain types.** A small immutable `Item` / `PageData` / `Query` model replaces separate Team, Project, TaskItem, Comment and Me classes. Collection behaviour is shared by per-feature Riverpod ViewModel subclasses; views still cannot import generated DTOs or call HTTP or SQL.
- **Edits and the outbox.** An edit merges into an undispatched pending create only while `attempts` is 0. Once dispatch may have happened, the original idempotency body is kept and a dependent write is queued. A definitive 422 rejection can be corrected with a fresh key.
- **Discard.** Discard removes the entity and its dependent local changes; rolling back one write inside an arbitrary dependent offline chain is not taught.
- **Task links.** Android task links use a separate `code101-tasks-flutter://app` filter. OAuth keeps the realm's fixed AppAuth scheme `com.code101.tasks`. The router keeps only path and query for the intended route. A custom scheme is not a verified HTTPS App Link.
- **Backend labels.** ASP.NET, Python and Go are proper names in Settings; all other authored texts are ARB keys. The labels are presets for one URL and do not mean three backends run at once.
- **WorkManager.** The plugin still applies the Kotlin Gradle plugin and Flutter prints a future-compatibility warning. Keep the template's compatibility flags in `android/gradle.properties`; do not change them to silence the warning.
- **Windows Gradle.** Kotlin incremental caches fail across drives; `kotlin.incremental=false` is in the shipped `android/gradle.properties`. Worker count and heap are bounded there too.

## Contract decisions honoured
The platform TDD section 12.1 Decision column applies: header names are case-insensitive; the client does not depend on team or project `If-None-Match`; JSON is compared structurally; `/health` is unauthenticated and its rate-limit headers are ignored; unknown, 413, 405, 415 and 503 errors remain RFC 9457 messages, with retryable 5xx and `Retry-After` support. No platform file was changed. `contract/openapi.yaml` is the byte-for-byte contract copy; run backend checks against the ASP.NET, Python or Go backend, not Rust.

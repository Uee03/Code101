# Flutter: Zero to Hero and Hero to Super Hero

Build Android apps with Flutter and Dart. 101 teaches Dart and the widget basics and ends with a task list app. 201 covers architecture, state, a generated API client, sign-in with OIDC and PKCE, a local database and offline sync, and ends with an app that talks to the shared platform contract. 301 is planned for later. Start at the level that matches you; the order is your choice. Every lesson shows all files, so you can type everything yourself; the source is optional.

<!-- requirements-link -->
**What to install:** every tool, SDK, package and Docker image this track needs is listed in [REQUIREMENTS.md](REQUIREMENTS.md).

<!-- verify-status:start -->
> **Verification (generated from the verify record):** 101: 12 of 12 labs pass; 201: 10 of 10 labs pass. Last run 2026-12-02, Windows 11. A lab counts as verified when its code ran in a clean folder and printed what the lesson shows. Live state: [VERIFY-STATUS](../../docs/VERIFY-STATUS.md).
<!-- verify-status:end -->

## Install once (before lesson 01 of 101)
Lesson 01 walks through every step with expected output and a fix for each red line of `flutter doctor`: [101 lesson 01, Steps 1 to 6](101-zero-to-hero/phase-1-first-app/01-install-and-first-app.md). The short list:

| Tool | Version | Why | Windows (PowerShell) | macOS | Linux (Ubuntu/Debian) | Check | Download |
|---|---|---|---|---|---|---|---|
| Git | any current | Flutter fetches parts of itself with it | `winget install --id Git.Git -e` | `xcode-select --install` | `sudo apt-get install -y curl git unzip xz-utils zip libglu1-mesa` | `git --version` prints `git version 2.x` | https://git-scm.com/downloads |
| Android Studio | current stable | Android SDK, command-line tools, emulator | `winget install --id Google.AndroidStudio -e` | `brew install --cask android-studio` | `sudo snap install android-studio --classic` | start it once; the **Standard** wizard downloads the SDK | https://developer.android.com/studio |
| Flutter SDK (with Dart) | 3.50.1 (Dart 3.14.0) | The toolkit | unzip to `%USERPROFILE%\develop\flutter`, add `...\flutter\bin` to the user PATH | unzip to `~/develop/flutter`, add `bin` to PATH | untar to `~/develop/flutter`, add `bin` to PATH | `flutter --version` first line starts `Flutter 3.50.1`; `flutter doctor` shows green `[✓]` for Flutter, Android toolchain and Android Studio | https://docs.flutter.dev/install/archive |
| An Android emulator or phone | any recent Android | Where the app runs | Android Studio **Device Manager**, or a phone with USB debugging on | same | same | `flutter devices` lists it | lesson 01 Step 6 |

About 15 GB of free disk. Android only: red `Chrome`, `Visual Studio`, `Xcode` or `Linux toolchain` lines in `flutter doctor` do not matter here. The 201 lessons add packages, and from lesson 04 on a running platform backend (Keycloak and one backend); each 201 lesson lists what it needs in "Before you start".

## Work folder
Every 101 lesson creates its project in `~/code101/flutter101` (Windows: `$HOME\code101\flutter101`), and each lesson says which project to continue in. Type your own work there, outside the downloaded source.

## What you learn
- **101:** install Flutter and the Android toolchain, Dart basics, collections, classes and async, widgets and layout, `setState`, lists and forms, navigation, theming, HTTP and JSON, local storage, accessibility, a task list app.
- **201:** feature-first structure and MVVM, Riverpod, go_router, a generated API client with dio, RFC 9457 problem details, OIDC PKCE login with secure storage, a local database, an offline cache and sync queue, accessibility and performance, a task app against the platform contract.

## Prerequisites (recommendations, not gates)
| Level | It helps if you can already |
|---|---|
| 101 | Nothing. Any field. You need an Android emulator (Android Studio) or an Android phone; lesson 01 sets both up |
| 201 | Build and run a 101-level app: widgets, `setState`, navigation, forms, HTTP and JSON (everything in 101); the [mobile-flutter capstone](../../capstones/mobile-flutter/README.md) is the natural next step |

## Levels and lessons

### 101 Zero to Hero (12 lessons, about 14 to 18 h)
| Phase | Lesson | Time |
|---|---|---|
| 1 | [01. Install Flutter and the Android toolchain, create and run a first app](101-zero-to-hero/phase-1-first-app/01-install-and-first-app.md) | 90-120 min |
| 1 | [02. Dart basics: types, null safety and functions](101-zero-to-hero/phase-1-first-app/02-dart-basics.md) | 60-80 min |
| 1 | [03. Dart collections, classes and async basics](101-zero-to-hero/phase-1-first-app/03-dart-collections-classes-async.md) | 75-90 min |
| 1 | [04. Widgets and layout](101-zero-to-hero/phase-1-first-app/04-widgets-and-layout.md) | 75-90 min |
| 2 | [05. StatelessWidget, StatefulWidget and setState](101-zero-to-hero/phase-2-building/05-state-and-setstate.md) | 60-75 min |
| 2 | [06. Lists, forms and input](101-zero-to-hero/phase-2-building/06-lists-forms-and-input.md) | 75-90 min |
| 2 | [07. Navigation](101-zero-to-hero/phase-2-building/07-navigation.md) | 60-75 min |
| 2 | [08. Theming and assets](101-zero-to-hero/phase-2-building/08-theming-and-assets.md) | 60-80 min |
| 3 | [09. HTTP and JSON](101-zero-to-hero/phase-3-data-and-polish/09-http-and-json.md) | 75-90 min |
| 3 | [10. Local storage with shared_preferences](101-zero-to-hero/phase-3-data-and-polish/10-local-storage.md) | 60-80 min |
| 3 | [11. Accessibility and adaptive layout](101-zero-to-hero/phase-3-data-and-polish/11-accessibility-and-adaptive-layout.md) | 60-80 min |
| 3 | [12. Project: a task list app](101-zero-to-hero/phase-3-data-and-polish/12-project-task-list.md) | 100-130 min (two sittings) |

### 201 Hero to Super Hero (10 lessons, about 15 to 19 h)
| Phase | Lesson | Time |
|---|---|---|
| 1 | [01. Feature-first structure and MVVM with repositories](201-hero-to-super-hero/phase-1-architecture-and-state/01-feature-first-and-mvvm.md) | 70-90 min |
| 1 | [02. State with Riverpod](201-hero-to-super-hero/phase-1-architecture-and-state/02-state-with-riverpod.md) | 70-90 min |
| 1 | [03. Navigation with go_router](201-hero-to-super-hero/phase-1-architecture-and-state/03-navigation-with-go-router.md) | 75-95 min |
| 2 | [04. A generated API client (swagger_parser) with dio](201-hero-to-super-hero/phase-2-network-and-auth/04-generated-api-client.md) | 80-100 min |
| 2 | [05. Errors and RFC 9457 problem details](201-hero-to-super-hero/phase-2-network-and-auth/05-errors-and-problem-details.md) | 70-90 min |
| 2 | [06. OIDC PKCE login with flutter_appauth and secure storage](201-hero-to-super-hero/phase-2-network-and-auth/06-oidc-pkce-login.md) | 90-110 min |
| 3 | [07. A local database](201-hero-to-super-hero/phase-3-offline-and-quality/07-local-database.md) | 100-120 min |
| 3 | [08. Offline cache and a sync queue](201-hero-to-super-hero/phase-3-offline-and-quality/08-offline-cache-and-sync-queue.md) | 120-150 min |
| 3 | [09. Accessibility and performance basics](201-hero-to-super-hero/phase-3-offline-and-quality/09-accessibility-and-performance.md) | 90-110 min |
| 3 | [10. Project: a task app against the platform contract](201-hero-to-super-hero/phase-3-offline-and-quality/10-project-task-app.md) | 150-180 min |

301 is planned for later. The capstone that uses these skills in a full app is [capstones/mobile-flutter](../../capstones/mobile-flutter/README.md) (it talks to the [platform contract](../../capstones/platform/README.md) served by any backend capstone). Times are first-timer estimates from the lesson front matter.

## Get the source (optional)
The ready-made source is in ONE ZIP, [`packs/flutter.zip`](../../packs/flutter.zip): unzip it once and open `flutter/<level-folder>/<phase-folder>/<lesson>/`. Or open https://github.com/Uee03/Code101, choose **Code > Download ZIP**, and use `source/flutter/<level-folder>/...`. Each lesson has `code/`, `exercise/starter/` and `exercise/solution/`. Type your own work in a fresh folder outside the download.

## Toolchain note
- **Flutter 3.50.1** and **Dart 3.14.0**, Android only: you need Android Studio or a device. Material is the separate package `material_ui` 1.11.1 since Flutter 3.50.
- 101 packages include flutter_svg 2.5.0, http 1.6.0 and shared_preferences 2.5.6; 201 adds flutter_riverpod 3.5.0, go_router 18.1.4, dio 5.11.1, swagger_parser 2.3.0, flutter_appauth 13.0.0 and flutter_secure_storage 11.2.0. Each lesson names its packages in "Before you start".
- These are teaching versions read on 2026-11-23 from the capstone TDD and pub.dev, not a claim that they are the newest.

## Tracking files
Flutter has no separate 201 plan: **[_BRIEF-101.md](_BRIEF-101.md) and [_STATE-101.md](_STATE-101.md) cover both 101 and 201.** Terms are defined in the [glossary](GLOSSARY.md).

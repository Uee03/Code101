# Kotlin and Jetpack Compose: Zero to Hero and Hero to Super Hero

Build Android apps with Kotlin and Jetpack Compose. 101 teaches Kotlin and Compose from zero and ends with a task list app. 201 covers MVVM, Hilt, coroutines and Flow, a generated API client with Retrofit, OIDC sign-in with PKCE, Room, WorkManager and an offline sync queue, and ends with an app that talks to the shared platform contract. 301 is planned for later. Start at the level that matches you; the order is your choice. Every lesson shows all files, so you can type everything yourself; the source is optional.

> **Draft: written but not yet run.** All 22 lessons (12 in 101, 10 in 201) say `verified: not yet run`. They were prepared from the official documentation by reading the code; nothing was built or executed yet (no Android Studio, Gradle, emulator or device). If your tool prints something different, trust your tool and report it. Details: [docs/VERIFIED.md](../../docs/VERIFIED.md).

## What you learn
- **101:** install Android Studio, Kotlin variables, types and null safety, functions, collections and lambdas, classes and data classes, your first Compose app, layouts and Material 3, state, lists and navigation, ViewModel and StateFlow, coroutines and HTTP, saving data, a task list app.
- **201:** MVVM and clean layers, dependency injection with Hilt, coroutines and Flow in depth, Retrofit and OkHttp, RFC 9457 problem details, OIDC PKCE login with AppAuth, Room, WorkManager and offline sync, accessibility and performance, a task app against the platform contract.

## Prerequisites (recommendations, not gates)
| Level | It helps if you can already |
|---|---|
| 101 | Nothing. Any field. A computer that can run Android Studio (lesson 01 sets it up; most of its time is downloading) |
| 201 | Build and run a 101-level app: Compose, state, navigation, ViewModel, coroutines (everything in 101); the [mobile-kotlin capstone](../../capstones/mobile-kotlin/README.md) is the natural next step |

## Levels and lessons

### 101 Zero to Hero (12 lessons, about 13 to 16 h)
| Phase | Lesson | Time |
|---|---|---|
| 1 | [01. Install Android Studio and run your first Kotlin program](101-zero-to-hero/phase-1-kotlin-basics/01-install-and-first-program.md) | 75-90 min |
| 1 | [02. Variables, types and null safety](101-zero-to-hero/phase-1-kotlin-basics/02-variables-types-null-safety.md) | 45-60 min |
| 1 | [03. Functions, collections and lambdas](101-zero-to-hero/phase-1-kotlin-basics/03-functions-collections-lambdas.md) | 50-60 min |
| 1 | [04. Classes, data classes and objects](101-zero-to-hero/phase-1-kotlin-basics/04-classes-data-classes-objects.md) | 50-60 min |
| 2 | [05. Your first Compose app](101-zero-to-hero/phase-2-compose-basics/05-first-compose-app.md) | 90-120 min (two sittings) |
| 2 | [06. Layouts and Material 3](101-zero-to-hero/phase-2-compose-basics/06-layouts-and-material-3.md) | 60-75 min |
| 2 | [07. State and recomposition (remember)](101-zero-to-hero/phase-2-compose-basics/07-state-and-recomposition.md) | 60-75 min |
| 2 | [08. Lists (LazyColumn) and navigation](101-zero-to-hero/phase-2-compose-basics/08-lists-and-navigation.md) | 60-75 min |
| 3 | [09. ViewModel and StateFlow](101-zero-to-hero/phase-3-data-and-polish/09-viewmodel-and-stateflow.md) | 60-75 min |
| 3 | [10. Coroutines intro and calling an HTTP API](101-zero-to-hero/phase-3-data-and-polish/10-coroutines-and-http-api.md) | 75-90 min |
| 3 | [11. Saving data (DataStore, intro to Room)](101-zero-to-hero/phase-3-data-and-polish/11-saving-data.md) | 75-90 min |
| 3 | [12. Project: a task list app](101-zero-to-hero/phase-3-data-and-polish/12-project-task-list.md) | 90-120 min (two sittings) |

### 201 Hero to Super Hero (10 lessons, about 13.5 to 17 h)
| Phase | Lesson | Time |
|---|---|---|
| 1 | [01. MVVM and clean layers](201-hero-to-super-hero/phase-1-architecture/01-mvvm-and-clean-layers.md) | 75-90 min |
| 1 | [02. Dependency injection with Hilt](201-hero-to-super-hero/phase-1-architecture/02-dependency-injection-hilt.md) | 60-75 min |
| 1 | [03. Coroutines and Flow in depth](201-hero-to-super-hero/phase-1-architecture/03-coroutines-and-flow-in-depth.md) | 75-90 min |
| 2 | [04. A generated API client with Retrofit and OkHttp](201-hero-to-super-hero/phase-2-network-and-auth/04-generated-api-client.md) | 75-90 min |
| 2 | [05. Errors and RFC 9457 problem details](201-hero-to-super-hero/phase-2-network-and-auth/05-errors-and-problem-details.md) | 75-90 min |
| 2 | [06. OIDC PKCE login with AppAuth and secure token storage](201-hero-to-super-hero/phase-2-network-and-auth/06-oidc-pkce-appauth.md) | 90-120 min |
| 3 | [07. Room](201-hero-to-super-hero/phase-3-offline-and-quality/07-room.md) | 75-90 min |
| 3 | [08. WorkManager and an offline sync queue](201-hero-to-super-hero/phase-3-offline-and-quality/08-workmanager-offline-sync.md) | 90-120 min |
| 3 | [09. Accessibility and performance basics](201-hero-to-super-hero/phase-3-offline-and-quality/09-accessibility-and-performance.md) | 75-90 min |
| 3 | [10. Project: a task app against the platform contract](201-hero-to-super-hero/phase-3-offline-and-quality/10-project-task-app.md) | 120-150 min |

301 is planned for later. The capstone that uses these skills in a full app is [capstones/mobile-kotlin](../../capstones/mobile-kotlin/README.md) (it talks to the [platform contract](../../capstones/platform/README.md) served by any backend capstone). Times are first-timer estimates from the lesson front matter.

## Get the source (optional)
Ready-made ZIPs are in the repository folder [`packs/`](../../packs/): one per phase, named `kotlin-<level>-phase-<n>-<slug>.zip`, and one per level: `kotlin-101-all.zip` and `kotlin-201-all.zip`. Or open https://github.com/Uee03/Code101, choose **Code > Download ZIP**, and use `source/kotlin/<level-folder>/...`. Each lesson has `code/`, `exercise/starter/` and `exercise/solution/`. Type your own work in a fresh folder outside the download.

## Toolchain note
Versions match the capstone's `VERSIONS.md` and were read on 2026-11-23; they are teaching versions, not a claim that they are the newest.
- Android Studio with Android Gradle Plugin 9.5.1, Gradle 9.6.0, Kotlin 2.4.21, Compose BOM 2026.11.01. `compileSdk` 37, `targetSdk` 36, `minSdk` 26, JVM target 17.
- 201 adds Hilt 2.60.1, Room 2.8.5, WorkManager 2.12.0, Retrofit 3.0.0, OkHttp 5.5.1, AppAuth 0.11.1 and OpenAPI Generator 7.27.0. Each lesson names its libraries in "Before you start".

## Tracking files
Kotlin has no separate 201 plan: **[_BRIEF-101.md](_BRIEF-101.md) and [_STATE-101.md](_STATE-101.md) cover both 101 and 201.** Terms are defined in the [glossary](GLOSSARY.md).

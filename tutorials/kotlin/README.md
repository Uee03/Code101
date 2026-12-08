# Kotlin and Jetpack Compose: Zero to Hero and Hero to Super Hero

Build Android apps with Kotlin and Jetpack Compose. 101 teaches Kotlin and Compose from zero and ends with a task list app. 201 covers MVVM, Hilt, coroutines and Flow, a generated API client with Retrofit, OIDC sign-in with PKCE, Room, WorkManager and an offline sync queue, and ends with an app that talks to the shared platform contract. There is no 301 level for Kotlin. Start at the level that matches you; the order is your choice. Every lesson shows all files, so you can type everything yourself; the source is optional. Terms are defined in the [glossary](GLOSSARY.md).

<!-- requirements-link -->
**What to install:** every tool, SDK, package and Docker image this track needs is listed in [REQUIREMENTS.md](REQUIREMENTS.md).

<!-- verify-status:start -->
> **Verification (generated from the verify record):** 101: 12 of 12 labs pass; 201: 10 of 10 labs pass. Last run 2026-12-07, Windows 11. A lab counts as verified when its code ran in a clean folder and printed what the lesson shows. Live state: [VERIFY-STATUS](../../docs/VERIFY-STATUS.md).
<!-- verify-status:end -->

## Install checklist (do this once, before lesson 01)
Lesson 01 walks through every step with expected results; this table is the overview. You need 8 GB RAM and 8 GB free disk for Android Studio alone, and 16 GB RAM and 16 GB free disk to also run the emulator (official minimums, https://developer.android.com/studio/install).

| Tool | Version | Why | Windows (PowerShell) | macOS (Terminal) | Linux (Terminal) | Check |
|---|---|---|---|---|---|---|
| Android Studio ([download](https://developer.android.com/studio)) | current stable (Rabbit 3 \| 2026.2.3 at the time of writing) | The IDE: editor, Gradle runner, SDK Manager, emulator | `winget install --id Google.AndroidStudio -e` | `brew install --cask android-studio` | Download the `.tar.gz`, `sudo tar -xzf ~/Downloads/android-studio-*.tar.gz -C /opt`, start `/opt/android-studio/bin/studio` | Studio opens; **Help > About** (macOS **Android Studio > About Android Studio**) shows the version |
| JDK ([Temurin 17](https://adoptium.net/temurin/releases/?version=17)) | 17 or newer | Runs `gradlew` in a terminal (Studio has its own for the green buttons) | `winget install EclipseAdoptium.Temurin.17.JDK` | `brew install --cask temurin@17` | `sudo apt-get install openjdk-17-jdk` (Fedora: `sudo dnf install java-17-openjdk-devel`) | New terminal: `java -version` first line starts `openjdk version "17.` |
| Android SDK Platform 37 (37.2), Build-Tools 36.0.0 or newer, Platform-Tools, Emulator | as listed | Build and run apps (lesson 05 on) | Studio **SDK Manager** (lesson 01, Step 5) | same | same | SDK Manager shows the entries as installed |
| Hardware virtualization | n/a | Makes the emulator usable | Turn on **Windows Hypervisor Platform**: `Enable-WindowsOptionalFeature -Online -FeatureName HypervisorPlatform -All` in an administrator PowerShell, restart | Built in (Hypervisor.framework) | `sudo apt-get install qemu-kvm libvirt-daemon-system libvirt-clients bridge-utils cpu-checker` | Linux: `sudo kvm-ok` prints `KVM acceleration can be used`; any OS: `emulator -accel-check` (lesson 05, Step 8) |
| Gradle 9.6.0 and Kotlin 2.4.21 | pinned in the project files | Build tool and language | Not installed by you: the project's Gradle wrapper and plugin download them | same | same | `.\gradlew.bat --version` (Windows) or `./gradlew --version` prints `Gradle 9.6.0` (lesson 01, Step 10) |

No phone is needed: lesson 05 uses an emulator, with a real phone as the alternative. Level 201 lessons 04, 06 and 10 also need the platform stack (Docker and a backend capstone); their *Before you start* sections say how to start and stop it.

## What you learn
- **101:** install Android Studio, Kotlin variables, types and null safety, functions, collections and lambdas, classes and data classes, your first Compose app, layouts and Material 3, state, lists and navigation, ViewModel and StateFlow, coroutines and HTTP, saving data, a task list app.
- **201:** MVVM and clean layers, dependency injection with Hilt, coroutines and Flow in depth, Retrofit and OkHttp, RFC 9457 problem details, OIDC PKCE login with AppAuth, Room, WorkManager and offline sync, accessibility and performance, a task app against the platform contract.

## Prerequisites (recommendations, not gates)
| Level | It helps if you can already |
|---|---|
| 101 | Nothing. Any field. A computer that can run Android Studio (lesson 01 sets it up; most of its time is downloading) |
| 201 | Build and run a 101-level app: Compose, state, navigation, ViewModel, coroutines (everything in 101) |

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

### No Kotlin capstone
Kotlin has **no capstone of its own**. You practise with the lessons, and lesson 201/10 already runs a small Tasks and Teams client against the shared [platform contract](../../capstones/platform/README.md) served by any [backend capstone](../../capstones/backend-python/README.md). If you want more, build the full Tasks and Teams client (teams, projects, tasks with filters, edit and delete, conflicts, release build) in Kotlin against that contract as your own practice project; the practice specs in [capstones/_practice](../../capstones/_practice/README.md) show how to size one (for example P04, an offline-first mobile app). The [Flutter capstone](../../capstones/mobile-flutter/README.md) is the reference mobile client: the same contract and screens in another stack. It uses the same sign-in redirect scheme as the 201 lessons, so install only one of the two apps at a time.

Times are first-timer estimates from the lesson front matter.

## Get the source (optional)
The ready-made source is in ONE ZIP, [`packs/kotlin.zip`](../../packs/kotlin.zip): unzip it once and open `kotlin/<level-folder>/<phase-folder>/<lesson>/`. Or open https://github.com/Uee03/Code101, choose **Code > Download ZIP**, and use `source/kotlin/<level-folder>/...`. Each lesson has `code/`, `exercise/starter/` and `exercise/solution/`. Type your own work in a fresh folder outside the download.

## Toolchain note
Versions were read on 2026-11-23; they are teaching versions, not a claim that they are the newest. Android Studio itself is not pinned: install the current stable release (the Android Gradle Plugin 9.5 release notes list Gradle 9.6.0, Build-Tools 36.0.0 and JDK 17 as its minimums: https://developer.android.com/build/releases/agp-9-5-0-release-notes).
- Android Studio with Android Gradle Plugin 9.5.1, Gradle 9.6.0, Kotlin 2.4.21, Compose BOM 2026.11.01. `compileSdk` 37, `targetSdk` 36, `minSdk` 26, JVM target 17.
- 201 adds KSP 2.3.14, Hilt 2.60.1 with AndroidX Hilt 1.4.0, Room 2.8.5, WorkManager 2.12.0, Retrofit 3.0.0, OkHttp 5.5.1, AppAuth 0.11.1 and OpenAPI Generator 7.27.0. Each lesson names its libraries in "Before you start".

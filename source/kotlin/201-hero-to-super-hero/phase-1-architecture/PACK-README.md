# Kotlin 201, Phase 1: Architecture

Source pack for lessons 01 to 03 of **Kotlin 201 (Hero to Super Hero)**: MVVM and clean layers, Hilt, and coroutines and Flow in depth. The app, **Tasks Mini**, is a small Android client for the Tasks and Teams platform contract (package `com.code101.tasks`, application id `com.code101.tasks.lab`).
The optional source is also available at https://github.com/Uee03/Code101 under `source/kotlin/201-hero-to-super-hero/phase-1-architecture/` (**Code > Download ZIP**). Every file needed is shown in the lessons.

**Status: written (not run).** Nothing in this pack has been built or run yet.

| Folder | Lesson | You build / exercise |
|---|---|---|
| `01-mvvm-and-clean-layers` | MVVM and clean layers | three screens on a fake repository / `openCount` extension |
| `02-dependency-injection-hilt` | Dependency injection with Hilt | Hilt wiring of the same app / `TimeModule` |
| `03-coroutines-and-flow-in-depth` | Coroutines and Flow in depth | Flow repository, debounced search, events / `toOpenCount` |

Each lesson folder has `code/` (the whole project at the end of the lesson), `exercise/starter/` and `exercise/solution/` (only the changed files, full paths below `app/`) and `verify.json` (maintainer steps for a later run; learners can ignore it).

## How to run

Install the tools once as in Kotlin 101 lesson 01 (JDK 17 or newer, Android Studio, the Android SDK Platform 37 with Build-Tools 36.0.0 or newer, Platform-Tools and Emulator) and create an emulator as in 101 lesson 05, Step 8. Then, for the lesson you want:

1. In Android Studio choose **File > Open**, select that lesson's `code` folder and choose **Trust Project**.
2. Press **Sync Now** (banner or elephant icon). If the Build window asks for an SDK platform, accept it; if your SDK Manager lists a highest 37.x lower than 37.2, change `minorApiLevel = 2` in `app/build.gradle.kts` to that number.
3. Create the wrapper files: **View > Tool Windows > Gradle**, expand the project > **Tasks** > **build setup**, double-click **wrapper**. `gradlew`, `gradlew.bat` and the wrapper jar are not shipped in the pack, and `local.properties` is written by Studio for you.
4. Choose your emulator in the device drop-down next to **app** and press the green **Run** triangle.

## Needs

AGP 9.5.1, Gradle 9.6.0 (with a pinned SHA-256), Kotlin 2.4.21, KSP 2.3.14, Compose BOM 2026.11.01, Lifecycle 2.11.1, Navigation Compose 2.10.2, Hilt 2.60.1 and AndroidX Hilt 1.4.0 (from lesson 02), kotlinx coroutines 1.11.0, kotlinx serialization 1.13.0. These are the pins of the whole Kotlin track.
Lesson text: `tutorials/kotlin/201-hero-to-super-hero/phase-1-architecture/`.

Phases 2 and 3 (lessons 04 to 10) are in `phase-2-network-and-auth` and `phase-3-offline-and-quality`.

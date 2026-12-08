---
track: kotlin
level: 201
phase: 1
phase_name: architecture
lesson: 01
title: MVVM and clean layers
time: 75-90 min
prerequisites: [101-05, 101-09, 101-11]
versions: { android-gradle-plugin: "9.5.1", kotlin: "2.4.21", gradle: "9.6.0", compose-bom: "2026.11.01", lifecycle: "2.11.1", navigation-compose: "2.10.2", compileSdk: "37", minSdk: "26" }
verified: 2026-12-07 on Windows 11, Gradle 9.6.0, JDK 25
source: source/kotlin/201-hero-to-super-hero/phase-1-architecture/01-mvvm-and-clean-layers/
assets: []
---

# 01. MVVM and clean layers


## What you will be able to do
By the end of this lesson you will be able to:
- explain MVVM and the three layers `ui`, `domain` and `data`, and state the dependency rule;
- build three screens (Teams, Projects, Tasks) on a fake repository behind a domain interface;
- model loading, success and failure with one generic `UiState` and show it with one shared composable;
- navigate with type-safe `@Serializable` routes and decide when a use case is worth it.

## Recap
1. In 101 lesson 09, what did a ViewModel keep alive and why? <details><summary>Answer</summary>The screen's state across a rotation, because it outlives the activity.</details>
2. In 101 lesson 11, what did the repository hide from the ViewModel? <details><summary>Answer</summary>Where data comes from: Room, DataStore or the network.</details>

## Why it matters
A restaurant works because roles are separate: the dining room (what the guest sees), the recipes and menu (what the restaurant promises) and the kitchen supply chain (where the food comes from). If the waiter cooked and bought the food, every change would break something else. In 101 your task app already had these roles in embryo. This lesson names them, separates them in packages, and states one rule that keeps them separate.

## What you will build
**Tasks Mini**, a small version of the Tasks and Teams client: Teams, then Projects of a team, then Tasks of a project with an "add task" field, all from an in-memory fake. The slice is the base for lessons 02 to 10; the fake is replaced by the real platform API from lesson 04 on.

```mermaid
flowchart LR
    subgraph UI["ui layer"]
        S["Screens (Compose)"]
        VM["ViewModels"]
    end
    subgraph DOM["domain layer (plain Kotlin)"]
        M["models"]
        R["repository interfaces"]
    end
    subgraph DATA["data layer"]
        I["repository implementations"]
        X["remote, local, auth"]
    end
    S --> VM --> R
    VM --> M
    I -.->|"implements"| R
    I --> X
```
The dependency rule is `ui -> domain <- data`: `ui` and `data` both know `domain`, but `domain` knows neither, and `ui` never imports `data`.

## Before you start
- Prerequisite lessons: Kotlin 101 lessons 05 (first Compose app), 09 (ViewModel and StateFlow) and 11 (saving data).
- Time: about 75 to 90 minutes. Memory: 16 GB RAM recommended (`gradle.properties` below gives Gradle 3 GB).
- Folder you work in: `code101/tasks-mini` inside your Documents folder (created in Step 1). Lessons 02 to 10 keep editing this same folder.
- Source pack (optional): every file is shown in full in this lesson, so you can follow without it. The finished code, the exercise starter and the solution are in the
  course repository https://github.com/Uee03/Code101 under `source/kotlin/201-hero-to-super-hero/phase-1-architecture/01-mvvm-and-clean-layers/` (on that page choose **Code, Download ZIP**, or run
  `git clone https://github.com/Uee03/Code101.git`).
- Naming: the project is called `TasksMini`, the Kotlin package `com.code101.tasks` (the package the redirect scheme in lesson 06 is built from) and the application id `com.code101.tasks.lab`. Android identifies an installed app by its application id, so this id differs from the Flutter capstone's `com.code101.tasks.flutter` and both can be installed. From lesson 06 both claim the same sign-in redirect scheme; install one at a time then.

### What to install
Nothing new: everything comes from Kotlin 101 lesson 01. Install steps per operating system, download URLs and check commands are in [Kotlin 101 lesson 01, Steps 1 to 5](../../101-zero-to-hero/phase-1-kotlin-basics/01-install-and-first-program.md). If you finished 101, check this table and continue.

| Tool | Version this level uses | Why you need it | Check (expected result) |
|---|---|---|---|
| JDK | 17 or newer | Runs Gradle when you type `gradlew` in a terminal | New terminal: `java -version`; the first line starts with `openjdk version "17.` (or a newer number) |
| Android Studio | current stable; it must be new enough for Android Gradle Plugin 9.5.1 | Editor, build and emulator control | **Help > About** shows a version; if sync later says Studio is too old, use **Help > Check for Updates** (macOS: **Android Studio > Check for Updates**) |
| Android SDK Platform 37 (the file below asks for 37.2), Build-Tools 36.0.0 or newer, Platform-Tools, Emulator | as listed | Build and run the app, and `adb` | **Tools > SDK Manager**: the entries are ticked as installed |
| An emulator (AVD, API 26 or higher) or a USB phone | as in 101 lesson 05, Step 8 | Runs the app | **View > Tool Windows > Device Manager** lists a device |
| Gradle 9.6.0, Kotlin 2.4.21, Android Gradle Plugin 9.5.1, Compose BOM 2026.11.01 | named in the files below | Downloaded by Gradle on the first sync; you install none of them by hand | n/a |

New words: MVVM, layer, dependency rule, domain model, repository interface, `UiState`, generic, type-safe route, use case, module.

## Steps

### Step 1. Create the project folder and the Gradle files
1. Create the folder. Windows (PowerShell): `New-Item -ItemType Directory -Force -Path (Join-Path ([Environment]::GetFolderPath('MyDocuments')) 'code101\tasks-mini')`. macOS and Linux (Terminal): `mkdir -p ~/Documents/code101/tasks-mini`. Expected result: an empty folder `tasks-mini` (on Windows its full name looks like `C:\Users\<you>\Documents\code101\tasks-mini`).
2. In Android Studio choose **File > Open**, select `tasks-mini`, press **OK** and choose **Trust Project**. If Studio asks whether to open it in this window or a new one, either works. In the Project panel choose the **Project** view in the drop-down (not **Android**), so you see real folders. Expected result: an empty `tasks-mini` in the panel.
3. Create each file below: right-click the folder where it belongs in the Project panel, choose **New > File** and type the path shown after the folder (slashes create missing folders; if Studio refuses, create the folder first with **New > Directory**). Paste the content, and save with **Ctrl+S** (macOS **Cmd+S**).

The project is a normal Android app as in 101 lesson 05; differences are explained. Do **not** press Sync yet: Step 10 syncs once, after all files exist.

**File: `settings.gradle.kts`**
```kotlin
pluginManagement {
    repositories {
        google()
        mavenCentral()
        gradlePluginPortal()
    }
}
dependencyResolutionManagement {
    repositoriesMode.set(RepositoriesMode.FAIL_ON_PROJECT_REPOS)
    repositories {
        google()
        mavenCentral()
    }
}
rootProject.name = "TasksMini"
include(":app")
```
**File: `build.gradle.kts`**
```kotlin
plugins {
    alias(libs.plugins.android.application) apply false
    alias(libs.plugins.kotlin.compose) apply false
    alias(libs.plugins.kotlin.serialization) apply false
}
```
The `kotlin-serialization` plugin is new compared with 101 lesson 05: type-safe navigation routes are `@Serializable` classes.

**File: `gradle.properties`**
```properties
org.gradle.jvmargs=-Xmx3g -Dfile.encoding=UTF-8
org.gradle.workers.max=2
android.useAndroidX=true
kotlin.code.style=official
android.builtInKotlin=true
```
`org.gradle.workers.max=2` limits parallel workers, which keeps memory use friendly on laptops.

**File: `gradle/wrapper/gradle-wrapper.properties`**
```properties
distributionBase=GRADLE_USER_HOME
distributionPath=wrapper/dists
distributionUrl=https\://services.gradle.org/distributions/gradle-9.6.0-bin.zip
networkTimeout=10000
retries=0
retryBackOffMs=500
validateDistributionUrl=true
zipStoreBase=GRADLE_USER_HOME
zipStorePath=wrapper/dists
distributionSha256Sum=bbaeb2fef8710818cf0e261201dab964c572f92b942812df0c3620d62a529a01
```
`distributionSha256Sum` is new compared with 101: Gradle checks that the downloaded distribution has exactly this SHA-256 fingerprint. If a download were tampered with, the build would stop (supply-chain protection). The value is the fingerprint Gradle publishes for 9.6.0. The files `gradlew`, `gradlew.bat` and `gradle/wrapper/gradle-wrapper.jar` are not typed: Step 10 generates them with Gradle's `wrapper` task.

**File: `.gitignore`**
```text
**/build/
.gradle/
.idea/
local.properties
keystore.properties
*.jks
*.keystore
*.hprof
```
Signing material (`*.jks`, `keystore.properties`) is ignored from day one, so it cannot be committed by accident.

**File: `gradle/libs.versions.toml`**
```toml
[versions]
agp = "9.5.1"
kotlin = "2.4.21"
compose = "2026.11.01"
activity = "1.13.0"
lifecycle = "2.11.1"
navigation = "2.10.2"
serialization = "1.13.0"
coroutines = "1.11.0"

[libraries]
compose-bom = { module = "androidx.compose:compose-bom", version.ref = "compose" }
compose-material3 = { module = "androidx.compose.material3:material3" }
compose-ui = { module = "androidx.compose.ui:ui" }
compose-ui-tooling = { module = "androidx.compose.ui:ui-tooling" }
compose-ui-tooling-preview = { module = "androidx.compose.ui:ui-tooling-preview" }
activity-compose = { module = "androidx.activity:activity-compose", version.ref = "activity" }
lifecycle-runtime = { module = "androidx.lifecycle:lifecycle-runtime-compose", version.ref = "lifecycle" }
lifecycle-viewmodel = { module = "androidx.lifecycle:lifecycle-viewmodel-compose", version.ref = "lifecycle" }
navigation = { module = "androidx.navigation:navigation-compose", version.ref = "navigation" }
serialization = { module = "org.jetbrains.kotlinx:kotlinx-serialization-json", version.ref = "serialization" }
coroutines = { module = "org.jetbrains.kotlinx:kotlinx-coroutines-android", version.ref = "coroutines" }

[plugins]
android-application = { id = "com.android.application", version.ref = "agp" }
kotlin-compose = { id = "org.jetbrains.kotlin.plugin.compose", version.ref = "kotlin" }
kotlin-serialization = { id = "org.jetbrains.kotlin.plugin.serialization", version.ref = "kotlin" }
```
These are the pins of the whole Kotlin track (listed in the track's `README.md`); later lessons add libraries to this file when they need them.

**File: `app/build.gradle.kts`**
```kotlin
plugins {
    alias(libs.plugins.android.application)
    alias(libs.plugins.kotlin.compose)
    alias(libs.plugins.kotlin.serialization)
}

android {
    namespace = "com.code101.tasks"
    compileSdk { version = release(37) { minorApiLevel = 2 } }

    defaultConfig {
        applicationId = "com.code101.tasks.lab"
        minSdk = 26
        targetSdk = 36
        versionCode = 1
        versionName = "1.0"
    }

    buildFeatures {
        compose = true
    }

    compileOptions {
        sourceCompatibility = JavaVersion.VERSION_17
        targetCompatibility = JavaVersion.VERSION_17
    }
}

kotlin {
    compilerOptions {
        jvmTarget.set(org.jetbrains.kotlin.gradle.dsl.JvmTarget.JVM_17)
    }
}

dependencies {
    implementation(platform(libs.compose.bom))
    implementation(libs.compose.material3)
    implementation(libs.compose.ui)
    implementation(libs.compose.ui.tooling.preview)
    implementation(libs.activity.compose)
    implementation(libs.lifecycle.runtime)
    implementation(libs.lifecycle.viewmodel)
    implementation(libs.navigation)
    implementation(libs.serialization)
    implementation(libs.coroutines)
    debugImplementation(libs.compose.ui.tooling)
}
```
The file above writes `release(37) { minorApiLevel = 2 }` because the author had platform 37.2 installed. Step 10 says what to do when your SDK Manager lists a different 37.x.

### Step 2. Manifest and strings
Create the folder `app/src/main/res/values` (right-click `app` > **New > Directory**, type `src/main/res/values`), then the two files below.
**File: `app/src/main/AndroidManifest.xml`**
```xml
<?xml version="1.0" encoding="utf-8"?>
<manifest xmlns:android="http://schemas.android.com/apk/res/android">
    <application
        android:name=".TasksApplication"
        android:allowBackup="false"
        android:label="@string/app_name"
        android:theme="@android:style/Theme.Material.Light.NoActionBar">
        <activity
            android:name=".MainActivity"
            android:exported="true">
            <intent-filter>
                <action android:name="android.intent.action.MAIN" />
                <category android:name="android.intent.category.LAUNCHER" />
            </intent-filter>
        </activity>
    </application>
</manifest>
```
`allowBackup="false"` is a security default: app data is not copied to cloud backups.

**File: `app/src/main/res/values/strings.xml`**
```xml
<resources>
    <string name="app_name">Tasks Mini</string>
    <string name="teams">Teams</string>
    <string name="projects">Projects</string>
    <string name="tasks">Tasks</string>
    <string name="back">Back</string>
    <string name="retry">Retry</string>
    <string name="error_offline">The data could not be loaded. Check the connection and try again.</string>
    <string name="empty">Nothing here yet.</string>
    <string name="members">%1$d members</string>
    <string name="new_task">New task</string>
    <string name="add">Add</string>
    <string name="open_count">%1$d open</string>
    <string name="status_todo">To do</string>
    <string name="status_in_progress">In progress</string>
    <string name="status_blocked">Blocked</string>
    <string name="status_done">Done</string>
    <string name="status_cancelled">Cancelled</string>
</resources>
```
Every user-visible text lives here (the rule of this track: no string literals in `ui/` files).

### Step 3. The domain layer: plain Kotlin
Create the folders `app/src/main/kotlin/com/code101/tasks/domain/model` and `.../domain/repository`.

**File: `app/src/main/kotlin/com/code101/tasks/domain/model/Models.kt`**
```kotlin
package com.code101.tasks.domain.model

data class Team(
    val id: String,
    val name: String,
    val description: String,
    val memberCount: Int,
)

data class Project(
    val id: String,
    val teamId: String,
    val key: String,
    val name: String,
)

data class TaskItem(
    val id: String,
    val projectId: String,
    val title: String,
    val status: String,
    val version: Int,
    val syncState: String = "synced",
)
```
These are *domain* models: what the app means by a team, a project and a task. `status` is a string such as `todo`, `in_progress`, `blocked`, `done` or `cancelled`, the values of the platform contract. `version` and `syncState` are used from lesson 05 and 08. The domain imports nothing from Android.

**File: `app/src/main/kotlin/com/code101/tasks/domain/repository/TasksRepository.kt`**
```kotlin
package com.code101.tasks.domain.repository

import com.code101.tasks.domain.model.Project
import com.code101.tasks.domain.model.TaskItem
import com.code101.tasks.domain.model.Team

interface TasksRepository {
    suspend fun teams(): List<Team>

    suspend fun projects(teamId: String): List<Project>

    suspend fun tasks(projectId: String): List<TaskItem>

    suspend fun addTask(projectId: String, title: String): TaskItem
}
```
The interface is the *contract* between the UI and any source of data. It speaks domain language only.

### Step 4. The data layer: a fake behind the interface
Create `app/src/main/kotlin/com/code101/tasks/data/repository`.

**File: `app/src/main/kotlin/com/code101/tasks/data/repository/FakeTasksRepository.kt`**
```kotlin
package com.code101.tasks.data.repository

import com.code101.tasks.domain.model.Project
import com.code101.tasks.domain.model.TaskItem
import com.code101.tasks.domain.model.Team
import com.code101.tasks.domain.repository.TasksRepository
import java.util.UUID
import kotlinx.coroutines.delay

class FakeTasksRepository : TasksRepository {
    private val sampleTeams = listOf(
        Team("t1", "Platform Team", "Services and tooling", 4),
        Team("t2", "Mobile Team", "Android and iOS apps", 3),
    )
    private val sampleProjects = listOf(
        Project("p1", "t1", "PLAT", "API gateway"),
        Project("p2", "t2", "MOB", "Tasks app"),
    )
    private val sampleTasks = mutableListOf(
        TaskItem("k1", "p2", "Draw the login screen", "todo", 1),
        TaskItem("k2", "p2", "Wire the Retrofit client", "in_progress", 1),
        TaskItem("k3", "p1", "Write the OpenAPI file", "done", 3),
    )

    override suspend fun teams(): List<Team> {
        delay(300)
        return sampleTeams
    }

    override suspend fun projects(teamId: String): List<Project> {
        delay(300)
        return sampleProjects.filter { it.teamId == teamId }
    }

    override suspend fun tasks(projectId: String): List<TaskItem> {
        delay(300)
        return sampleTasks.filter { it.projectId == projectId }
    }

    override suspend fun addTask(projectId: String, title: String): TaskItem {
        delay(300)
        val task = TaskItem(UUID.randomUUID().toString(), projectId, title, "todo", 1)
        sampleTasks.add(task)
        return task
    }
}
```
`delay(300)` imitates network time, so loading states are visible. The names (Platform Team, Mobile Team) are the platform's seed teams.

### Step 5. Application, activity and theme
For now the "wiring" is manual: the `Application` creates the repository once. Lesson 02 replaces this with Hilt.

**File: `app/src/main/kotlin/com/code101/tasks/TasksApplication.kt`**
```kotlin
package com.code101.tasks

import android.app.Application
import com.code101.tasks.data.repository.FakeTasksRepository
import com.code101.tasks.domain.repository.TasksRepository

class TasksApplication : Application() {
    val repository: TasksRepository by lazy { FakeTasksRepository() }
}
```
The property's type is the *interface*, not the fake. Nothing outside this file knows which implementation is in use.

**File: `app/src/main/kotlin/com/code101/tasks/MainActivity.kt`**
```kotlin
package com.code101.tasks

import android.os.Bundle
import androidx.activity.ComponentActivity
import androidx.activity.compose.setContent
import androidx.activity.enableEdgeToEdge
import com.code101.tasks.ui.navigation.AppGraph
import com.code101.tasks.ui.theme.TasksTheme

class MainActivity : ComponentActivity() {
    override fun onCreate(savedInstanceState: Bundle?) {
        super.onCreate(savedInstanceState)
        enableEdgeToEdge()
        setContent {
            TasksTheme {
                AppGraph()
            }
        }
    }
}
```
**File: `app/src/main/kotlin/com/code101/tasks/ui/theme/Theme.kt`**
```kotlin
package com.code101.tasks.ui.theme

import androidx.compose.foundation.isSystemInDarkTheme
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.darkColorScheme
import androidx.compose.material3.lightColorScheme
import androidx.compose.runtime.Composable

@Composable
fun TasksTheme(
    darkTheme: Boolean = isSystemInDarkTheme(),
    content: @Composable () -> Unit,
) {
    MaterialTheme(
        colorScheme = if (darkTheme) darkColorScheme() else lightColorScheme(),
        content = content,
    )
}
```

### Step 6. One state type for every screen
**File: `app/src/main/kotlin/com/code101/tasks/ui/common/UiState.kt`**
```kotlin
package com.code101.tasks.ui.common

sealed interface UiState<out T> {
    data object Loading : UiState<Nothing>
    data class Success<T>(val data: T) : UiState<T>
    data class Failure(val messageRes: Int) : UiState<Nothing>
}
```
A **generic** type `UiState<T>` is one definition that works for lists of teams, of projects and of tasks. `out T` ("covariant") together with `Nothing` lets `Loading` and `Failure` be used as a `UiState` of *any* data type. `Failure` carries a string resource id, not a text, so the ViewModel never contains a user-visible string.

**File: `app/src/main/kotlin/com/code101/tasks/ui/components/Components.kt`**
```kotlin
package com.code101.tasks.ui.components

import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Box
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.PaddingValues
import androidx.compose.foundation.layout.fillMaxSize
import androidx.compose.foundation.layout.padding
import androidx.compose.material3.Button
import androidx.compose.material3.CircularProgressIndicator
import androidx.compose.material3.ExperimentalMaterial3Api
import androidx.compose.material3.Scaffold
import androidx.compose.material3.Text
import androidx.compose.material3.TextButton
import androidx.compose.material3.TopAppBar
import androidx.compose.runtime.Composable
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.res.stringResource
import androidx.compose.ui.semantics.heading
import androidx.compose.ui.semantics.semantics
import androidx.compose.ui.unit.dp
import com.code101.tasks.R
import com.code101.tasks.ui.common.UiState

@OptIn(ExperimentalMaterial3Api::class)
@Composable
fun AppScaffold(
    titleRes: Int,
    onBack: (() -> Unit)? = null,
    content: @Composable (PaddingValues) -> Unit,
) {
    Scaffold(
        topBar = {
            TopAppBar(
                title = {
                    Text(
                        text = stringResource(titleRes),
                        modifier = Modifier.semantics { heading() },
                    )
                },
                navigationIcon = {
                    if (onBack != null) {
                        TextButton(onClick = onBack) {
                            Text(stringResource(R.string.back))
                        }
                    }
                },
            )
        },
        content = content,
    )
}

@Composable
fun <T> UiStateContent(
    state: UiState<T>,
    onRetry: () -> Unit,
    modifier: Modifier = Modifier,
    content: @Composable (T) -> Unit,
) {
    when (state) {
        UiState.Loading -> Box(
            modifier = modifier.fillMaxSize(),
            contentAlignment = Alignment.Center,
        ) {
            CircularProgressIndicator()
        }
        is UiState.Failure -> Column(
            modifier = modifier.padding(16.dp),
            verticalArrangement = Arrangement.spacedBy(12.dp),
        ) {
            Text(text = stringResource(state.messageRes))
            Button(onClick = onRetry) {
                Text(stringResource(R.string.retry))
            }
        }
        is UiState.Success -> content(state.data)
    }
}

fun statusLabel(status: String): Int = when (status) {
    "todo" -> R.string.status_todo
    "in_progress" -> R.string.status_in_progress
    "blocked" -> R.string.status_blocked
    "done" -> R.string.status_done
    else -> R.string.status_cancelled
}
```
`AppScaffold` is the shared frame (title as a heading for TalkBack, optional Back). `UiStateContent` is written once and decides what each state looks like: a spinner, an error with a Retry button, or your content. Every screen gets consistent loading and error behaviour for free. `statusLabel` maps the contract's status text to a string resource.

### Step 7. Type-safe routes and the navigation graph
**File: `app/src/main/kotlin/com/code101/tasks/ui/navigation/Routes.kt`**
```kotlin
package com.code101.tasks.ui.navigation

import kotlinx.serialization.Serializable

@Serializable
data object TeamsRoute

@Serializable
data class ProjectsRoute(val teamId: String)

@Serializable
data class TasksRoute(val projectId: String)
```
In 101 lesson 08 a route was a text such as `"detail/{taskId}"` and you could misspell it. Here a route is a **class**: `ProjectsRoute(teamId = "t1")`. The compiler checks names and types of the arguments, and `@Serializable` lets Navigation turn them into a back-stack entry.

### Step 8. The three features (ViewModel and screen each)
Create the folders `ui/teams`, `ui/projects` and `ui/tasks` below `app/src/main/kotlin/com/code101/tasks`.

**File: `app/src/main/kotlin/com/code101/tasks/ui/teams/TeamsViewModel.kt`**
```kotlin
package com.code101.tasks.ui.teams

import androidx.lifecycle.ViewModel
import androidx.lifecycle.viewModelScope
import androidx.lifecycle.viewmodel.initializer
import androidx.lifecycle.viewmodel.viewModelFactory
import com.code101.tasks.R
import com.code101.tasks.domain.model.Team
import com.code101.tasks.domain.repository.TasksRepository
import com.code101.tasks.ui.common.UiState
import java.io.IOException
import kotlinx.coroutines.flow.MutableStateFlow
import kotlinx.coroutines.flow.StateFlow
import kotlinx.coroutines.flow.asStateFlow
import kotlinx.coroutines.launch

class TeamsViewModel(private val repository: TasksRepository) : ViewModel() {
    private val _state = MutableStateFlow<UiState<List<Team>>>(UiState.Loading)
    val state: StateFlow<UiState<List<Team>>> = _state.asStateFlow()

    init {
        load()
    }

    fun load() {
        viewModelScope.launch {
            _state.value = UiState.Loading
            _state.value = try {
                UiState.Success(repository.teams())
            } catch (e: IOException) {
                UiState.Failure(R.string.error_offline)
            }
        }
    }

    companion object {
        fun factory(repository: TasksRepository) = viewModelFactory {
            initializer { TeamsViewModel(repository) }
        }
    }
}
```
**File: `app/src/main/kotlin/com/code101/tasks/ui/teams/TeamsScreen.kt`**
```kotlin
package com.code101.tasks.ui.teams

import androidx.compose.foundation.clickable
import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.PaddingValues
import androidx.compose.foundation.layout.fillMaxSize
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.lazy.LazyColumn
import androidx.compose.foundation.lazy.items
import androidx.compose.material3.Card
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.Text
import androidx.compose.runtime.Composable
import androidx.compose.ui.Modifier
import androidx.compose.ui.res.stringResource
import androidx.compose.ui.unit.dp
import com.code101.tasks.R
import com.code101.tasks.domain.model.Team
import com.code101.tasks.ui.common.UiState
import com.code101.tasks.ui.components.AppScaffold
import com.code101.tasks.ui.components.UiStateContent

@Composable
fun TeamsScreen(
    state: UiState<List<Team>>,
    onRetry: () -> Unit,
    onOpenTeam: (String) -> Unit,
) {
    AppScaffold(titleRes = R.string.teams) { padding ->
        UiStateContent(
            state = state,
            onRetry = onRetry,
            modifier = Modifier.padding(padding),
        ) { teams ->
            if (teams.isEmpty()) {
                Text(text = stringResource(R.string.empty), modifier = Modifier.padding(16.dp))
            } else {
                LazyColumn(
                    modifier = Modifier.fillMaxSize(),
                    contentPadding = PaddingValues(16.dp),
                    verticalArrangement = Arrangement.spacedBy(12.dp),
                ) {
                    items(teams, key = { it.id }) { team ->
                        Card(
                            modifier = Modifier
                                .fillMaxWidth()
                                .clickable { onOpenTeam(team.id) },
                        ) {
                            Column(modifier = Modifier.padding(16.dp)) {
                                Text(team.name, style = MaterialTheme.typography.titleMedium)
                                Text(team.description)
                                Text(stringResource(R.string.members, team.memberCount))
                            }
                        }
                    }
                }
            }
        }
    }
}
```
**File: `app/src/main/kotlin/com/code101/tasks/ui/projects/ProjectsViewModel.kt`**
```kotlin
package com.code101.tasks.ui.projects

import androidx.lifecycle.ViewModel
import androidx.lifecycle.viewModelScope
import androidx.lifecycle.viewmodel.initializer
import androidx.lifecycle.viewmodel.viewModelFactory
import com.code101.tasks.R
import com.code101.tasks.domain.model.Project
import com.code101.tasks.domain.repository.TasksRepository
import com.code101.tasks.ui.common.UiState
import java.io.IOException
import kotlinx.coroutines.flow.MutableStateFlow
import kotlinx.coroutines.flow.StateFlow
import kotlinx.coroutines.flow.asStateFlow
import kotlinx.coroutines.launch

class ProjectsViewModel(
    private val repository: TasksRepository,
    private val teamId: String,
) : ViewModel() {
    private val _state = MutableStateFlow<UiState<List<Project>>>(UiState.Loading)
    val state: StateFlow<UiState<List<Project>>> = _state.asStateFlow()

    init {
        load()
    }

    fun load() {
        viewModelScope.launch {
            _state.value = UiState.Loading
            _state.value = try {
                UiState.Success(repository.projects(teamId))
            } catch (e: IOException) {
                UiState.Failure(R.string.error_offline)
            }
        }
    }

    companion object {
        fun factory(repository: TasksRepository, teamId: String) = viewModelFactory {
            initializer { ProjectsViewModel(repository, teamId) }
        }
    }
}
```
**File: `app/src/main/kotlin/com/code101/tasks/ui/projects/ProjectsScreen.kt`**
```kotlin
package com.code101.tasks.ui.projects

import androidx.compose.foundation.clickable
import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.PaddingValues
import androidx.compose.foundation.layout.fillMaxSize
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.lazy.LazyColumn
import androidx.compose.foundation.lazy.items
import androidx.compose.material3.Card
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.Text
import androidx.compose.runtime.Composable
import androidx.compose.ui.Modifier
import androidx.compose.ui.res.stringResource
import androidx.compose.ui.unit.dp
import com.code101.tasks.R
import com.code101.tasks.domain.model.Project
import com.code101.tasks.ui.common.UiState
import com.code101.tasks.ui.components.AppScaffold
import com.code101.tasks.ui.components.UiStateContent

@Composable
fun ProjectsScreen(
    state: UiState<List<Project>>,
    onRetry: () -> Unit,
    onOpenProject: (String) -> Unit,
    onBack: () -> Unit,
) {
    AppScaffold(titleRes = R.string.projects, onBack = onBack) { padding ->
        UiStateContent(
            state = state,
            onRetry = onRetry,
            modifier = Modifier.padding(padding),
        ) { projects ->
            if (projects.isEmpty()) {
                Text(text = stringResource(R.string.empty), modifier = Modifier.padding(16.dp))
            } else {
                LazyColumn(
                    modifier = Modifier.fillMaxSize(),
                    contentPadding = PaddingValues(16.dp),
                    verticalArrangement = Arrangement.spacedBy(12.dp),
                ) {
                    items(projects, key = { it.id }) { project ->
                        Card(
                            modifier = Modifier
                                .fillMaxWidth()
                                .clickable { onOpenProject(project.id) },
                        ) {
                            Column(modifier = Modifier.padding(16.dp)) {
                                Text(project.name, style = MaterialTheme.typography.titleMedium)
                                Text(project.key)
                            }
                        }
                    }
                }
            }
        }
    }
}
```
**File: `app/src/main/kotlin/com/code101/tasks/ui/tasks/TasksViewModel.kt`**
```kotlin
package com.code101.tasks.ui.tasks

import androidx.lifecycle.ViewModel
import androidx.lifecycle.viewModelScope
import androidx.lifecycle.viewmodel.initializer
import androidx.lifecycle.viewmodel.viewModelFactory
import com.code101.tasks.R
import com.code101.tasks.domain.model.TaskItem
import com.code101.tasks.domain.repository.TasksRepository
import com.code101.tasks.ui.common.UiState
import java.io.IOException
import kotlinx.coroutines.flow.MutableStateFlow
import kotlinx.coroutines.flow.StateFlow
import kotlinx.coroutines.flow.asStateFlow
import kotlinx.coroutines.launch

class TasksViewModel(
    private val repository: TasksRepository,
    private val projectId: String,
) : ViewModel() {
    private val _state = MutableStateFlow<UiState<List<TaskItem>>>(UiState.Loading)
    val state: StateFlow<UiState<List<TaskItem>>> = _state.asStateFlow()

    init {
        load()
    }

    fun load() {
        viewModelScope.launch {
            _state.value = UiState.Loading
            _state.value = try {
                UiState.Success(repository.tasks(projectId))
            } catch (e: IOException) {
                UiState.Failure(R.string.error_offline)
            }
        }
    }

    fun addTask(title: String) {
        val clean = title.trim()
        if (clean.isEmpty()) return
        viewModelScope.launch {
            try {
                repository.addTask(projectId, clean)
                _state.value = UiState.Success(repository.tasks(projectId))
            } catch (e: IOException) {
                _state.value = UiState.Failure(R.string.error_offline)
            }
        }
    }

    companion object {
        fun factory(repository: TasksRepository, projectId: String) = viewModelFactory {
            initializer { TasksViewModel(repository, projectId) }
        }
    }
}
```
**File: `app/src/main/kotlin/com/code101/tasks/ui/tasks/TasksScreen.kt`**
```kotlin
package com.code101.tasks.ui.tasks

import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.Row
import androidx.compose.foundation.layout.fillMaxSize
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.lazy.LazyColumn
import androidx.compose.foundation.lazy.items
import androidx.compose.material3.Button
import androidx.compose.material3.Card
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.OutlinedTextField
import androidx.compose.material3.Text
import androidx.compose.runtime.Composable
import androidx.compose.runtime.getValue
import androidx.compose.runtime.mutableStateOf
import androidx.compose.runtime.saveable.rememberSaveable
import androidx.compose.runtime.setValue
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.res.stringResource
import androidx.compose.ui.unit.dp
import com.code101.tasks.R
import com.code101.tasks.domain.model.TaskItem
import com.code101.tasks.ui.common.UiState
import com.code101.tasks.ui.components.AppScaffold
import com.code101.tasks.ui.components.UiStateContent
import com.code101.tasks.ui.components.statusLabel

@Composable
fun TasksScreen(
    state: UiState<List<TaskItem>>,
    onRetry: () -> Unit,
    onAdd: (String) -> Unit,
    onBack: () -> Unit,
) {
    var draft by rememberSaveable { mutableStateOf("") }

    AppScaffold(titleRes = R.string.tasks, onBack = onBack) { padding ->
        Column(
            modifier = Modifier
                .padding(padding)
                .padding(16.dp),
            verticalArrangement = Arrangement.spacedBy(12.dp),
        ) {
            Row(
                modifier = Modifier.fillMaxWidth(),
                verticalAlignment = Alignment.CenterVertically,
                horizontalArrangement = Arrangement.spacedBy(8.dp),
            ) {
                OutlinedTextField(
                    value = draft,
                    onValueChange = { draft = it },
                    label = { Text(stringResource(R.string.new_task)) },
                    singleLine = true,
                    modifier = Modifier.weight(1f),
                )
                Button(
                    onClick = {
                        onAdd(draft)
                        draft = ""
                    },
                    enabled = draft.isNotBlank(),
                ) {
                    Text(stringResource(R.string.add))
                }
            }
            UiStateContent(
                state = state,
                onRetry = onRetry,
                modifier = Modifier.weight(1f),
            ) { tasks ->
                if (tasks.isEmpty()) {
                    Text(text = stringResource(R.string.empty))
                } else {
                    LazyColumn(
                        modifier = Modifier.fillMaxSize(),
                        verticalArrangement = Arrangement.spacedBy(12.dp),
                    ) {
                        items(tasks, key = { it.id }) { task ->
                            Card(modifier = Modifier.fillMaxWidth()) {
                                Column(modifier = Modifier.padding(16.dp)) {
                                    Text(task.title, style = MaterialTheme.typography.titleMedium)
                                    Text(stringResource(statusLabel(task.status)))
                                }
                            }
                        }
                    }
                }
            }
        }
    }
}
```

### Step 9. The graph that connects it all
**File: `app/src/main/kotlin/com/code101/tasks/ui/navigation/AppGraph.kt`**
```kotlin
package com.code101.tasks.ui.navigation

import androidx.compose.runtime.Composable
import androidx.compose.runtime.getValue
import androidx.compose.ui.platform.LocalContext
import androidx.lifecycle.compose.collectAsStateWithLifecycle
import androidx.lifecycle.viewmodel.compose.viewModel
import androidx.navigation.compose.NavHost
import androidx.navigation.compose.composable
import androidx.navigation.compose.rememberNavController
import androidx.navigation.toRoute
import com.code101.tasks.TasksApplication
import com.code101.tasks.ui.projects.ProjectsScreen
import com.code101.tasks.ui.projects.ProjectsViewModel
import com.code101.tasks.ui.tasks.TasksScreen
import com.code101.tasks.ui.tasks.TasksViewModel
import com.code101.tasks.ui.teams.TeamsScreen
import com.code101.tasks.ui.teams.TeamsViewModel

@Composable
fun AppGraph() {
    val navController = rememberNavController()
    val application = LocalContext.current.applicationContext as TasksApplication
    val repository = application.repository

    NavHost(navController = navController, startDestination = TeamsRoute) {
        composable<TeamsRoute> {
            val viewModel: TeamsViewModel = viewModel(factory = TeamsViewModel.factory(repository))
            val state by viewModel.state.collectAsStateWithLifecycle()
            TeamsScreen(
                state = state,
                onRetry = viewModel::load,
                onOpenTeam = { teamId -> navController.navigate(ProjectsRoute(teamId)) },
            )
        }
        composable<ProjectsRoute> { entry ->
            val route = entry.toRoute<ProjectsRoute>()
            val viewModel: ProjectsViewModel =
                viewModel(factory = ProjectsViewModel.factory(repository, route.teamId))
            val state by viewModel.state.collectAsStateWithLifecycle()
            ProjectsScreen(
                state = state,
                onRetry = viewModel::load,
                onOpenProject = { projectId -> navController.navigate(TasksRoute(projectId)) },
                onBack = { navController.popBackStack() },
            )
        }
        composable<TasksRoute> { entry ->
            val route = entry.toRoute<TasksRoute>()
            val viewModel: TasksViewModel =
                viewModel(factory = TasksViewModel.factory(repository, route.projectId))
            val state by viewModel.state.collectAsStateWithLifecycle()
            TasksScreen(
                state = state,
                onRetry = viewModel::load,
                onAdd = viewModel::addTask,
                onBack = { navController.popBackStack() },
            )
        }
    }
}
```
This is the only place that knows both the ViewModels and the repository instance.

### Step 10. Sync, install the SDK platform if asked, generate the wrapper
1. Click **Sync Now** in the banner at the top of the editor (or the elephant icon in the toolbar, **Sync Project with Gradle Files**). The first sync downloads Gradle 9.6.0, the Android plugin and the libraries: expect several minutes. Watch **View > Tool Windows > Build**. Expected result: it ends without red errors.
2. If the Build window says that an SDK platform is missing (typical wording: `failed to find Platform SDK with path: platforms;android-37`), click the link it offers, or follow 101 lesson 05 Step 7 item 2: **Settings > Languages & Frameworks > Android SDK > SDK Platforms**, tick **Android SDK Platform 37.2** (use **Show Package Details**), press **Apply**. If the highest 37.x that your SDK Manager lists is lower than 37.2, change `minorApiLevel = 2` in `app/build.gradle.kts` to that number and sync again.
3. Generate the wrapper files as in 101 lesson 01 Step 10: **View > Tool Windows > Gradle**, expand `TasksMini` > **Tasks** > **build setup**, double-click **wrapper** (if there is no **Tasks** node, press **Execute Gradle Task**, type `wrapper` and press **Enter**). Expected result: `gradlew`, `gradlew.bat` and `gradle/wrapper/gradle-wrapper.jar` appear in the Project panel, and `gradle-wrapper.properties` still names `gradle-9.6.0-bin.zip`.
4. Make sure an emulator exists: **View > Tool Windows > Device Manager** must list one device (create one as in 101 lesson 05 Step 8 if the list is empty).

## Run it
Predict before you run: the Mobile Team has one project, "Tasks app". How many tasks will you see inside it, and what do you expect to see for about 300 ms after you open each screen?

1. In the toolbar choose your emulator in the device drop-down (next to **app**).
2. Press the green **Run** triangle. The first build takes a few minutes; the emulator starts if it is not running, installs the app and opens it.

Expected result (derived from the code): a **Teams** screen with "Platform Team" (4 members) and "Mobile Team" (3 members), after a short spinner. Tap **Mobile Team**: **Projects** shows "Tasks app" (key MOB). Tap it: **Tasks** shows "Draw the login screen" (To do) and "Wire the Retrofit client" (In progress). Type a title and press **Add**: the list reloads with the new task as "To do". The system Back gesture or the **Back** button goes up one level.

### Optional: check the build from a terminal
In the Studio Terminal (**View > Tool Windows > Terminal**, it opens in the project root), run: Windows (PowerShell) `.\gradlew.bat assembleDebug --console=plain`; macOS and Linux `./gradlew assembleDebug --console=plain`. The same check works in lessons 02 to 10.

Expected output (typical), the end of it:
```text
> Task :app:assembleDebug

BUILD SUCCESSFUL in 1m 12s
```
The time and the number of tasks differ on your machine; the last lines must say **BUILD SUCCESSFUL**.

## How it works
**MVVM.** *Model* is the data and rules (domain and data layers); *View* is the Compose screens, which only draw state and report events; *ViewModel* sits between: it holds the state as a `StateFlow` and exposes functions such as `load` and `addTask`. State flows down, events flow up (101 lesson 09).

**The dependency rule.** `ui` imports `domain`; `data` imports `domain`; `domain` imports nothing of Android. Check your imports: no file in `ui/` mentions `data.repository`. Only `TasksApplication` (and, from lesson 02, the DI module) knows the concrete class. The payoff: you can swap the fake for the network, then for a database, without touching a single screen or ViewModel; and the domain can be understood without knowing Android. The official architecture guide (see Best practice) recommends this separation, with the domain layer *optional* for small apps.

**One module, packages for layers.** We keep one Gradle module and enforce the layers by package names. Splitting into modules per layer would enforce the rule at compile time but costs build complexity; it is outside this track.

**Generic `UiState` and the shared composable.** Instead of three copies of "if loading … else if error …", `UiState<T>` and `UiStateContent` appear once. A `sealed` hierarchy means `when` must handle all three states. Misconception: a boolean `isLoading` plus a nullable `error` would be simpler. It allows impossible combinations (loading *and* error); the sealed type allows exactly three valid states.

**Failure carries a resource id.** ViewModels are plain Kotlin classes that must not hold user text, or you could not translate it or follow the string rule. `R.string.error_offline` is only a number.

**Type-safe routes.** `composable<ProjectsRoute> { entry -> entry.toRoute<ProjectsRoute>() }` reads the argument back as a typed object. No string parsing, no `NavType` boilerplate.

**ViewModel factories (for now).** Each ViewModel needs the repository (and an id), and Android can only create a ViewModel without arguments by default. `viewModelFactory { initializer { ... } }` gives Android a recipe. Writing that by hand for every ViewModel is exactly the repeated chore that dependency injection removes in lesson 02.

**Why this, not that.**

| Question | Choice here | Alternative | Why |
|---|---|---|---|
| State holder | ViewModel + `StateFlow` | `LiveData`; Compose `mutableStateOf` inside the ViewModel | Flows compose with Room and Retrofit later and are plain Kotlin; `mutableStateOf` ties the ViewModel to Compose |
| Architecture style | MVVM, unidirectional data flow | MVI with one reducer | MVVM is what the official guide teaches; MVI adds ceremony that this app does not need |
| Use cases | None yet | A class per action ("GetTeams", "AddTask") | A use case earns its place only when logic merges repositories or is reused (for example a "sync everything" use case that drives several repositories); a class that only forwards one call is noise |
| Modules | One | One per layer | Simplicity; modularisation is outside this track |
| Fake data | In-memory repository | Hard-coded lists in ViewModels | The interface boundary is the point; the fake can be swapped for the real thing |

**Where to go next.** Lesson 02 wires this same app with Hilt. The Flutter capstone (`capstones/mobile-flutter/tutorials/phase-3-screens/03-screens.md`) builds the same screens with the same `UiState` idea in another stack.

## Try it
1. **Guided:** create `domain/model/TaskStats.kt` from the starter and write the body: count the tasks that are neither `done` nor `cancelled`. It is plain Kotlin, so no Android is needed.

**File: `app/src/main/kotlin/com/code101/tasks/domain/model/TaskStats.kt`**
```kotlin
package com.code101.tasks.domain.model

import com.code101.tasks.domain.model.TaskItem

// TODO: return how many tasks are still open: every status except "done" and "cancelled"
fun List<TaskItem>.openCount(): Int = 0
```
Expected: the file compiles (Build > Make Project). The visible check is item 2: the two sample tasks of "Tasks app" are `todo` and `in_progress`, so the count is `2`.
2. **Change:** show the count above the list. In `TasksScreen.kt` (a) add the import `import com.code101.tasks.domain.model.openCount` next to the other `com.code101.tasks.domain.model` import; (b) inside the lambda `{ tasks ->`, in the `else {` branch, insert this line directly above `LazyColumn(`: `Text(text = stringResource(R.string.open_count, tasks.openCount()))` (the string `open_count` already exists in `strings.xml`). Run the app: open Mobile Team, then "Tasks app"; expected: the line **2 open** above the two tasks. Add a task: it becomes **3 open**.
3. **Stretch (optional):** write down which layer should own "a task counts as open unless it is done or cancelled", and why that is not a ViewModel decision. Would you make it a use case? Defend your answer in three sentences.

<details><summary>Solution</summary>

**File: `app/src/main/kotlin/com/code101/tasks/domain/model/TaskStats.kt`**
```kotlin
package com.code101.tasks.domain.model

fun List<TaskItem>.openCount(): Int =
    count { it.status != "done" && it.status != "cancelled" }
```
An extension function in the domain is enough: it is a business rule, pure and reusable, and it needs no class. A use case would add nothing because it merges no repositories.

</details>

## Check yourself
1. State the dependency rule in one line. <details><summary>Answer</summary>`ui -> domain <- data`: ui and data depend on domain; domain depends on neither; ui never imports data.</details>
2. Why does `UiState.Failure` hold an `Int` and not a `String`? <details><summary>Answer</summary>The ViewModel stays free of user-visible text; the id is resolved to a translatable resource in the UI.</details>
3. Why is a boolean `isLoading` plus `error: String?` a weaker model than a sealed `UiState`? <details><summary>Answer</summary>It permits impossible combinations; the sealed type has exactly the valid states and forces `when` to cover them.</details>
4. Find the bug: `TeamsScreen` imports `com.code101.tasks.data.repository.FakeTasksRepository`. <details><summary>Answer</summary>The ui layer must not import data; ask the ViewModel, which holds the interface.</details>

## Common mistakes
| Symptom or error text | Cause | Fix |
|---|---|---|
| `Unresolved reference 'toRoute'` (typical message) | Missing import `androidx.navigation.toRoute` | Add the import |
| An error that a class is not serializable or a route cannot be found (typical) | The `kotlin-serialization` plugin is missing in the app module, or `@Serializable` is missing | Add the plugin and the annotation, sync |
| `ClassCastException` for `TasksApplication` at start (typical) | `android:name=".TasksApplication"` missing in the manifest | Add it to `<application>` |
| The spinner never stops | The coroutine threw a non-`IOException` | The fake never throws; if you edited it, catch the right exception |
| A new task shows after the reload but disappears on restart | The fake is in memory | Expected; persistence arrives in lesson 07 |
| `The term 'gradlew.bat' is not recognized` (Windows) or `./gradlew: No such file` (typical) | The wrapper was not generated yet, or the terminal is not in the project root | Do Step 10 item 3; use the Studio Terminal, which starts in the project root |
| Sync fails with `failed to find Platform SDK with path: platforms;android-37` (typical) | The SDK platform is missing | Step 10 item 2 |

## Best practice
Separate the UI, optional domain and data layers; expose state from ViewModels and depend on repository interfaces. Source: Guide to app architecture https://developer.android.com/topic/architecture and Architecture recommendations https://developer.android.com/topic/architecture/recommendations

## Going further
- Android's modularisation guide (optional reading): https://developer.android.com/topic/modularization
- The platform contract this app talks to from lesson 04 on: `capstones/platform/README.md`.

## Summary
- You explained MVVM and the three layers and the dependency rule.
- You built three screens on a fake repository behind a domain interface.
- You modelled screen state with a generic sealed `UiState` and one shared composable.
- You used type-safe `@Serializable` routes and saw why use cases are not automatic.

## Next lesson
02. Dependency injection with Hilt: replace the hand-written factories and the Application wiring.

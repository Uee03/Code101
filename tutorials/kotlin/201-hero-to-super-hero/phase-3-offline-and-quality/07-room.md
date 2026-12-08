---
track: kotlin
level: 201
phase: 3
phase_name: offline-and-quality
lesson: 07
title: Room
time: 75-90 min
prerequisites: [201-03, 201-05]
versions: { room: "2.8.5", ksp: "2.3.14", hilt: "2.60.1", kotlin: "2.4.21" }
verified: 2026-12-07 on Windows 11, Gradle 9.6.0, JDK 25
source: source/kotlin/201-hero-to-super-hero/phase-3-offline-and-quality/07-room/
assets: []
---

# 07. Room


## What you will be able to do
- design Room entities, a DAO that returns `Flow`s, and a database with an exported schema;
- make the database the single source the screens read, with the network only updating it;
- replace a table's rows atomically with `@Transaction`;
- write a `Migration` and say why a shipped schema version is never edited.

## Recap
1. What did the repository interface in lesson 03 promise about reads? <details><summary>Answer</summary>They are `Flow`s that keep emitting; writes and refreshes are `suspend` functions.</details>
2. Why is `screenState` happy to show cached data after a failed refresh? <details><summary>Answer</summary>A refresh failure should not hide data the user already has.</details>
3. Where does `@Binds` pick the implementation? <details><summary>Answer</summary>In `RepositoryModule`; one line changes the whole app's data source.</details>

## Why it matters
Until now the cache was a variable: close the app and it was gone, and opening it offline showed nothing. A phone is often in a lift or a tunnel. An **offline-first** app treats the local database as the truth the screens read; the network only *updates* that database. **Room** is Google's layer over SQLite: typed entities, compile-time-checked SQL and `Flow` results that re-emit whenever a table changes.

## What you will build
Teams, Projects and Tasks are stored in three tables. The repository's `refresh...` calls fetch from the API and replace the rows in a transaction; the screens observe the tables. After one successful load you can switch to airplane mode, kill the app and still open all three screens.

```mermaid
erDiagram
    TEAMS ||--o{ PROJECTS : has
    PROJECTS ||--o{ TASKS : has
    TEAMS {
        text id PK
        text name
        text description
        int member_count
    }
    PROJECTS {
        text id PK
        text team_id
        text key
        text name
    }
    TASKS {
        text id PK
        text project_id
        text title
        text status
        int version
        text sync_state
    }
```
```mermaid
flowchart LR
    S["Screen"] -->|"observes"| VM["ViewModel"] -->|"Flow"| R["OfflineFirstTasksRepository"]
    R -->|"Flow"| D[("Room")]
    R -->|"refresh: fetch"| N["RemoteDataSource"]
    N -->|"replace rows in a transaction"| D
```

## Before you start
- **Lessons:** 01 to 06 of this level done. You work in the Android Studio project `tasks-mini` (folder `Documents/code101/tasks-mini`, package `com.code101.tasks`) as it was at the end of [lesson 06](../phase-2-network-and-auth/06-oidc-pkce-appauth.md): open it in Android Studio (**File > Open**) and let Gradle sync. Time: about 75 to 90 minutes.
**Tools** (installed once in earlier lessons; Docker Desktop is the only one that may be new to you):

| Tool | Version | Why you need it | Install | Check and expected result |
|---|---|---|---|---|
| Android Studio | current stable | builds and runs the app, hosts the emulator | [101 lesson 01](../../101-zero-to-hero/phase-1-kotlin-basics/01-install-and-first-program.md), Steps 3 to 5 | **Help > About** (macOS: **Android Studio > About Android Studio**) shows a version |
| JDK | 17 or newer | runs `gradlew` in a terminal | 101 lesson 01, Step 2 | `java -version`: first line starts `openjdk version "17.` or a newer number |
| Android SDK Platform 37, Platform-Tools (`adb`), an emulator | as in [101 lesson 05](../../101-zero-to-hero/phase-2-compose-basics/05-first-compose-app.md) | an emulator or phone to run the app; `adb` forwards a port | 101 lessons 01 and 05 | `adb version` prints `Android Debug Bridge version ...` (if the command is not found, use the full path: Windows `$env:LOCALAPPDATA\Android\Sdk\platform-tools\adb.exe`, macOS `~/Library/Android/sdk/platform-tools/adb`, Linux `~/Android/Sdk/platform-tools/adb`) |
| Docker Desktop (Linux containers) with Compose | 29.x, Compose v2 or newer | runs the backend, Postgres and Keycloak the app talks to | install steps in the [backend-python README](../../../../capstones/backend-python/README.md), "What to install" | `docker compose version` prints a line starting `Docker Compose version` |

Gradle (9.6.0), the Android Gradle Plugin (9.5.1) and Kotlin (2.4.21) come with the project. Gradle downloads Room 2.8.5 and KSP 2.3.14 the first time you sync after Step 1; you install nothing by hand for them.

- **Source pack (optional):** https://github.com/Uee03/Code101 under `source/kotlin/201-hero-to-super-hero/phase-3-offline-and-quality/07-room/` (**Code, Download ZIP**, or `git clone https://github.com/Uee03/Code101.git`). Every file you need is shown below.

### Start the backend
The app signs in at Keycloak and loads data from the API, so start them once. `<repo>` is the folder where you cloned or unzipped Code101.
1. Start **Docker Desktop** and wait until it reports that the engine is running.
2. Open a terminal in the backend folder. Windows (PowerShell): `cd <repo>\capstones\backend-python\source\phase-5-hardening\05-hardening\code`. macOS and Linux: `cd <repo>/capstones/backend-python/source/phase-5-hardening/05-hardening/code`.
3. Copy the settings file (once). Windows: `Copy-Item .env.example .env`. macOS and Linux: `cp .env.example .env`. The values in it are fake local passwords; change nothing. `.env` is ignored by Git.
4. Run `docker compose up -d --build --wait`. The first run downloads images and can take several minutes. Expected: the output ends with one `Healthy` line each for `code-db-1`, `code-keycloak-1` and `code-api-1`.
5. Check the API. Windows: `curl.exe http://localhost:8000/health`. macOS and Linux: `curl http://localhost:8000/health`. Expected: JSON that contains `"status"` with the value `ok` and `"database"` with the value `up` (spacing may differ).
6. With the emulator running, forward the Keycloak port once per emulator start: `adb reverse tcp:8180 tcp:8180` (it typically prints `8180`). Why: the platform fixes the sign-in address to `http://localhost:8180/realms/tasksteams`, so the emulator must reach its *own* `localhost:8180`. The API needs no rule: the app calls it at `10.0.2.2:8000`, the emulator's name for your computer.
7. When you are completely done with the lessons of this phase, stop and delete everything in the same folder: `docker compose down -v --remove-orphans`.

Typical failure at step 4: `Bind for 127.0.0.1:8000 failed: port is already allocated` (the same for 8180 or 5432). Another program or an older stack uses that port. Find it (Windows: `netstat -ano | findstr :8000`; macOS and Linux: `lsof -i :8000`), stop it, or run `docker compose down -v --remove-orphans` in the folder of the other stack, then repeat step 4. The ASP.NET and Go backends (`capstones/backend-dotnet`, `capstones/backend-go`) also work and start as in their READMEs; run one backend at a time. Seeded sign-in users (fake, local only): `alice` / `alice-local-fake`, `bob` / `bob-local-fake`, `carol` / `carol-local-fake`. Carol is in "Mobile Team".

**What changes in this lesson:** `libs.versions.toml` and `app/build.gradle.kts` (a few lines each, Step 1); new files `Entities.kt`, `CacheDao.kt`, `TasksDatabase.kt`, `DatabaseModule.kt`, `OfflineFirstTasksRepository.kt`; `RepositoryModule.kt` is replaced in full (Step 5); `RemoteTasksRepository.kt` is deleted (Step 5). Every other file stays exactly as it was in lesson 06.

New words: entity, DAO, `@Query`, primary key, index, schema export, transaction, migration, source of truth, offline-first.

## Steps

### Step 1. Libraries and the schema folder
1. In Android Studio open `gradle/libs.versions.toml` (**Project** view, folder `gradle`). Add one line at the end of the `[versions]` block, after the `datastore` line:

**File: `gradle/libs.versions.toml`** (changed lines)
```toml
appauth = "0.11.1"
datastore = "1.3.0"
room = "2.8.5"
```
2. In the `[libraries]` block add three lines after the `datastore = { ... }` line:
```toml
datastore = { module = "androidx.datastore:datastore-preferences", version.ref = "datastore" }
room-runtime = { module = "androidx.room:room-runtime", version.ref = "room" }
room-ktx = { module = "androidx.room:room-ktx", version.ref = "room" }
room-compiler = { module = "androidx.room:room-compiler", version.ref = "room" }
```
3. Open `app/build.gradle.kts` (the one inside the `app` folder, not the root one). Between the closing `}` of the `kotlin { ... }` block and the line `dependencies {` insert the `ksp { ... }` block. The `kotlin` block is shown only so you can find the place; do not change it:

**File: `app/build.gradle.kts`** (changed regions)
```kotlin
kotlin {
    compilerOptions {
        jvmTarget.set(org.jetbrains.kotlin.gradle.dsl.JvmTarget.JVM_17)
    }
}

ksp {
    arg("room.schemaLocation", "$projectDir/schemas")
}
```
4. Inside `dependencies { ... }`, add three lines after `implementation(libs.datastore)` and before `debugImplementation(libs.compose.ui.tooling)`:
```kotlin
    implementation(libs.datastore)
    implementation(libs.room.runtime)
    implementation(libs.room.ktx)
    ksp(libs.room.compiler)
```
5. Click **Sync Now** in the banner at the top of the editor (or **File > Sync Project with Gradle Files**). Expected: the **Build** tool window finishes without a red error and the banner disappears. Typical failure: `Could not resolve androidx.room:room-runtime:...` means no internet connection or a mistyped version string.

`ksp { arg("room.schemaLocation", ...) }` tells the Room compiler where to write a JSON description of every schema version (`app/schemas/.../1.json`). **Commit that folder.** It is the record that migrations are checked against and the proof of what version 1 looked like.

### Step 2. Entities
Create the file: in the **Project** tool window switch the drop-down at its top from **Android** to **Project**, right-click the folder `app/src/main/kotlin/com/code101/tasks/data`, choose **New > File**, type `local/Entities.kt` (the slash creates the new folder `local`) and press Enter. Paste the code below and press Ctrl+S (macOS: Cmd+S). Every other new file in this lesson is created the same way (right-click the parent folder, **New > File**, type the path below it, paste the content).

**File: `app/src/main/kotlin/com/code101/tasks/data/local/Entities.kt`**
```kotlin
package com.code101.tasks.data.local

import androidx.room.ColumnInfo
import androidx.room.Entity
import androidx.room.Index
import androidx.room.PrimaryKey
import com.code101.tasks.domain.model.Project
import com.code101.tasks.domain.model.TaskItem
import com.code101.tasks.domain.model.Team

@Entity(tableName = "teams")
data class TeamRow(
    @PrimaryKey val id: String,
    val name: String,
    val description: String,
    @ColumnInfo(name = "member_count") val memberCount: Int,
)

@Entity(tableName = "projects", indices = [Index("team_id")])
data class ProjectRow(
    @PrimaryKey val id: String,
    @ColumnInfo(name = "team_id") val teamId: String,
    val key: String,
    val name: String,
)

@Entity(tableName = "tasks", indices = [Index("project_id")])
data class TaskRow(
    @PrimaryKey val id: String,
    @ColumnInfo(name = "project_id") val projectId: String,
    val title: String,
    val status: String,
    val version: Int,
    @ColumnInfo(name = "sync_state") val syncState: String,
)

fun Team.toRow() = TeamRow(id, name, description, memberCount)

fun TeamRow.toDomain() = Team(id, name, description, memberCount)

fun Project.toRow() = ProjectRow(id, teamId, key, name)

fun ProjectRow.toDomain() = Project(id, teamId, key, name)

fun TaskItem.toRow() = TaskRow(id, projectId, title, status, version, syncState)

fun TaskRow.toDomain() = TaskItem(id, projectId, title, status, version, syncState)
```
- Rows are *data-layer* classes. The domain models stay free of Room annotations, so the domain does not depend on a database library. The mapping functions are the border.
- `@PrimaryKey val id: String` uses the server's UUID as the key. Replacing a row with the same id updates it.
- `@ColumnInfo(name = "member_count")` gives the column a SQL-style name; Kotlin names stay camelCase.
- `Index("team_id")` makes "projects of this team" fast; Room warns when a foreign-key-like column has no index.
- Dates are not stored in this slice. A fuller app stores `updated_at`, `created_at` and more; the principle is the same.

### Step 3. The DAO
**File: `app/src/main/kotlin/com/code101/tasks/data/local/CacheDao.kt`**
```kotlin
package com.code101.tasks.data.local

import androidx.room.Dao
import androidx.room.Insert
import androidx.room.OnConflictStrategy
import androidx.room.Query
import androidx.room.Transaction
import kotlinx.coroutines.flow.Flow

@Dao
abstract class CacheDao {
    @Query("SELECT * FROM teams ORDER BY name")
    abstract fun observeTeams(): Flow<List<TeamRow>>

    @Query("SELECT * FROM projects WHERE team_id = :teamId ORDER BY name")
    abstract fun observeProjects(teamId: String): Flow<List<ProjectRow>>

    @Query("SELECT * FROM tasks WHERE project_id = :projectId ORDER BY title")
    abstract fun observeTasks(projectId: String): Flow<List<TaskRow>>

    @Insert(onConflict = OnConflictStrategy.REPLACE)
    abstract suspend fun upsertTeams(rows: List<TeamRow>)

    @Insert(onConflict = OnConflictStrategy.REPLACE)
    abstract suspend fun upsertProjects(rows: List<ProjectRow>)

    @Insert(onConflict = OnConflictStrategy.REPLACE)
    abstract suspend fun upsertTasks(rows: List<TaskRow>)

    @Query("DELETE FROM teams")
    abstract suspend fun clearTeams()

    @Query("DELETE FROM projects WHERE team_id = :teamId")
    abstract suspend fun clearProjects(teamId: String)

    @Query("DELETE FROM tasks WHERE project_id = :projectId")
    abstract suspend fun clearTasks(projectId: String)

    @Transaction
    open suspend fun replaceTeams(rows: List<TeamRow>) {
        clearTeams()
        upsertTeams(rows)
    }

    @Transaction
    open suspend fun replaceProjects(teamId: String, rows: List<ProjectRow>) {
        clearProjects(teamId)
        upsertProjects(rows)
    }

    @Transaction
    open suspend fun replaceTasks(projectId: String, rows: List<TaskRow>) {
        clearTasks(projectId)
        upsertTasks(rows)
    }
}
```
- Functions that return `Flow` are not `suspend`: Room runs the query on its own executor and re-emits when any table in the query changes.
- `@Insert(onConflict = REPLACE)` makes "insert or update by primary key" (an *upsert*).
- `@Transaction` on `replace...` runs the delete and the insert as **one unit**: observers see either the old list or the new one, never an empty list in between, and a crash cannot leave half of it. It is why the DAO is an `abstract class`: a transaction body needs a real function.
- Room validates the SQL against the entities while building. A typo in a column name is a build error, not a crash.

### Step 4. The database and its module
**File: `app/src/main/kotlin/com/code101/tasks/data/local/TasksDatabase.kt`**
```kotlin
package com.code101.tasks.data.local

import androidx.room.Database
import androidx.room.RoomDatabase

@Database(
    entities = [TeamRow::class, ProjectRow::class, TaskRow::class],
    version = 1,
    exportSchema = true,
)
abstract class TasksDatabase : RoomDatabase() {
    abstract fun cacheDao(): CacheDao
}
```
**File: `app/src/main/kotlin/com/code101/tasks/di/DatabaseModule.kt`**
```kotlin
package com.code101.tasks.di

import android.content.Context
import androidx.room.Room
import com.code101.tasks.data.local.CacheDao
import com.code101.tasks.data.local.TasksDatabase
import dagger.Module
import dagger.Provides
import dagger.hilt.InstallIn
import dagger.hilt.android.qualifiers.ApplicationContext
import dagger.hilt.components.SingletonComponent
import javax.inject.Singleton

@Module
@InstallIn(SingletonComponent::class)
object DatabaseModule {
    @Provides
    @Singleton
    fun database(@ApplicationContext context: Context): TasksDatabase =
        Room.databaseBuilder(context, TasksDatabase::class.java, "tasks.db").build()

    @Provides
    fun cacheDao(database: TasksDatabase): CacheDao = database.cacheDao()
}
```
One database instance per process (`@Singleton`): two instances over one file would not see each other's cache invalidation. The DAO is cheap to hand out, so it is unscoped.

### Step 5. The repository reads the database
1. Delete the old repository: in the **Project** view right-click `app/src/main/kotlin/com/code101/tasks/data/repository/RemoteTasksRepository.kt`, choose **Delete**, confirm. If Android Studio warns that the class is used in `RepositoryModule`, choose **Delete Anyway**; you fix that file in item 3.
2. Create the new repository:

**File: `app/src/main/kotlin/com/code101/tasks/data/repository/OfflineFirstTasksRepository.kt`**
```kotlin
package com.code101.tasks.data.repository

import com.code101.tasks.data.local.CacheDao
import com.code101.tasks.data.local.toDomain
import com.code101.tasks.data.local.toRow
import com.code101.tasks.data.remote.RemoteDataSource
import com.code101.tasks.domain.model.Project
import com.code101.tasks.domain.model.TaskItem
import com.code101.tasks.domain.model.Team
import com.code101.tasks.domain.repository.TasksRepository
import java.util.UUID
import javax.inject.Inject
import kotlinx.coroutines.flow.Flow
import kotlinx.coroutines.flow.map

class OfflineFirstTasksRepository @Inject constructor(
    private val dao: CacheDao,
    private val remote: RemoteDataSource,
) : TasksRepository {
    override fun teams(query: String): Flow<List<Team>> =
        dao.observeTeams().map { rows ->
            rows.filter { it.name.contains(query, ignoreCase = true) }.map { it.toDomain() }
        }

    override fun projects(teamId: String): Flow<List<Project>> =
        dao.observeProjects(teamId).map { rows -> rows.map { it.toDomain() } }

    override fun tasks(projectId: String): Flow<List<TaskItem>> =
        dao.observeTasks(projectId).map { rows -> rows.map { it.toDomain() } }

    override suspend fun refreshTeams() {
        dao.replaceTeams(remote.teams().map { it.toRow() })
    }

    override suspend fun refreshProjects(teamId: String) {
        dao.replaceProjects(teamId, remote.projects(teamId).map { it.toRow() })
    }

    override suspend fun refreshTasks(projectId: String) {
        dao.replaceTasks(projectId, remote.tasks(projectId).map { it.toRow() })
    }

    override suspend fun addTask(projectId: String, title: String) {
        val created = remote.createTask(projectId, title, UUID.randomUUID().toString())
        dao.upsertTasks(listOf(created.toRow()))
    }
}
```
3. Replace the whole content of the existing file with this one (it differs from lesson 06 in the import and in the class named in `@Binds`):

**File: `app/src/main/kotlin/com/code101/tasks/di/RepositoryModule.kt`**
```kotlin
package com.code101.tasks.di

import com.code101.tasks.data.repository.OfflineFirstTasksRepository
import com.code101.tasks.domain.repository.TasksRepository
import dagger.Binds
import dagger.Module
import dagger.hilt.InstallIn
import dagger.hilt.components.SingletonComponent
import javax.inject.Singleton

@Module
@InstallIn(SingletonComponent::class)
abstract class RepositoryModule {
    @Binds
    @Singleton
    abstract fun tasksRepository(impl: OfflineFirstTasksRepository): TasksRepository
}
```
Notice what did **not** change: no ViewModel, screen or domain file. Swapping the in-memory cache for Room was one new class and one `@Binds` line, which is the proof that the layering of lessons 01 and 02 pays off.

Predict before you run: load the Mobile Team's tasks while online. Then switch the emulator to airplane mode and force-stop the app. Which of the three screens still has data after the restart, and what does the Teams screen show about the failed refresh?

## Run it
1. Make sure the backend runs and `adb reverse tcp:8180 tcp:8180` was done for this emulator start (see **Start the backend** above).
2. In Android Studio choose the **app** run configuration and your emulator in the toolbar and press the green **Run** button (Shift+F10; macOS: Ctrl+R). Gradle builds first; the first build creates `app/schemas/com.code101.tasks.data.local.TasksDatabase/1.json`.
3. In the app press **Sign in**, sign in as `carol` / `carol-local-fake` in the browser tab, then open Teams, **Mobile Team**, its project and its tasks.
4. Turn on airplane mode on the emulator (swipe down from the top edge twice, tap the **Airplane mode** tile). Force-stop the app: **Settings > Apps > Tasks Mini > Force stop** (the app is listed under its label). Open the app again from the launcher.
5. Expected (derived from the code): you are still signed in; Teams shows the saved teams at once (the refresh fails silently because data exists, per `screenState`), and the Mobile Team, its project and its tasks open from the database.
6. To look inside the database: **View > Tool Windows > App Inspection**, open the **Database Inspector** tab, choose the running process and double-click `tasks.db`; the tables `teams`, `projects` and `tasks` hold rows. Turn airplane mode off again.

### Optional: check the build from a terminal
Open a terminal in the project root `Documents/code101/tasks-mini` (Android Studio: **View > Tool Windows > Terminal**). Windows (PowerShell): `.\gradlew.bat assembleDebug --console=plain`. macOS and Linux: `./gradlew assembleDebug --console=plain`. If the wrapper scripts `gradlew` and `gradlew.bat` are missing from that folder, create them as in 101 lesson 01, Step 10.

Expected output (typical), the end of it:
```text
> Task :app:assembleDebug

BUILD SUCCESSFUL in 1m 12s
```
The time and the number of tasks differ on your machine; the last lines must say **BUILD SUCCESSFUL**.

The generated client in `app/src/main/kotlin-generated` is not retyped in this lesson: it is the output of `openApiGenerate` from lesson 04, which explains how it is made and shows an excerpt.

## How it works
**Source of truth.** Screens never read the network. The only path to the screen is *network, then database, then flow, then UI*. That removes the "which copy is right" question, makes every state reproducible offline, and gives the UI one thing to observe.

**Flow from Room.** `observeTasks` is a *cold* flow with an observer on the table: each write to `tasks` triggers the query again and the new list arrives. The ViewModel's `stateIn(WhileSubscribed)` from lesson 03 shares one collection among all subscribers.

**Atomic replace.** Fetch first, then replace inside one transaction. If the fetch fails nothing is deleted. Caveat: replacing the whole list is fine for hundreds of rows; for large caches update rows individually, and do not claim performance without measuring.

**Schema evolution.** Version 1 is released as soon as an installed app has it. After that you never edit it: you raise `version` and add a `Migration(1, 2)` whose SQL turns a version-1 database into a version-2 one. Room compares the result with the exported schema and fails fast if they disagree. The exercise writes one.

**Why this, not that.**

| Choice | Alternative | Why |
|---|---|---|
| Room | SQLDelight; raw SQLite | typed DAOs that return `Flow`, SQL checked at build time, schema export for migrations |
| Domain models separate from rows | annotate the domain classes | the domain stays free of library annotations; a table change does not leak into the UI |
| Replace the project's rows in a transaction | delete everything, then insert | readers never see a partial or empty state |
| `exportSchema = true` + committed JSON | no export | migrations can be verified and history is documented |

**Privacy.** The cache holds only what the screens show. Sign-out in a full app can offer "also delete offline data"; `database.clearAllTables()` is the tool (lesson 10 notes where it belongs). `allowBackup=false` and the extraction rules keep it out of cloud backups.

**Where to go next.** Lesson 08 adds an `outbox` table and a sync state to this schema.

## Try it
1. **Guided:** a new column `description` is needed on `tasks`. Do this in order (use a copy of your project or undo it before lesson 08, see the note after the solution):
   1. In `Entities.kt`, in `TaskRow`, add `@ColumnInfo(defaultValue = "''") val description: String = ""` after the `syncState` property (the declared default value makes Room's schema check match the migrated table).
   2. In `TasksDatabase.kt`, change `version = 1` to `version = 2`.
   3. In `DatabaseModule.kt`, change the builder line to `Room.databaseBuilder(context, TasksDatabase::class.java, "tasks.db").addMigrations(MIGRATION_1_2).build()` and add `import com.code101.tasks.data.local.MIGRATION_1_2`.
   4. Create `Migrations.kt` with the starter below (same folder as `Entities.kt`) and fill in the TODO.

**File: `app/src/main/kotlin/com/code101/tasks/data/local/Migrations.kt`**
```kotlin
package com.code101.tasks.data.local

import androidx.room.migration.Migration
import androidx.sqlite.db.SupportSQLiteDatabase

// TODO: a Migration from schema version 1 to 2 that adds the column description (text, never null,
// default empty text) to the table tasks. Use db.execSQL with an ALTER TABLE statement.
val MIGRATION_1_2: Migration = object : Migration(1, 2) {
    override fun migrate(db: SupportSQLiteDatabase) {
    }
}
```
Expected: run the app over the existing version-1 install (do not uninstall it): the app opens without losing the cached data, and `app/schemas/.../2.json` appears next to `1.json`.

Before you start lesson 08, undo steps 1 to 4 (or restore lesson 07's `code` folder): lesson 08 also moves the database to version 2, but with the outbox table, and the two version-2 schemas conflict. Uninstall the app from the emulator (long-press its icon > **App info > Uninstall**) so no version-2 database of the exercise remains.
2. **Change:** compare `1.json` and `2.json`. Which `createSql` line changed, and does it match your `ALTER TABLE` result?
3. **Stretch (optional):** find out why `fallbackToDestructiveMigration(dropAllTables = true)` is acceptable for a cache that can be re-downloaded but not for the outbox you add in lesson 08.

<details><summary>Solution</summary>

**File: `app/src/main/kotlin/com/code101/tasks/data/local/Migrations.kt`**
```kotlin
package com.code101.tasks.data.local

import androidx.room.migration.Migration
import androidx.sqlite.db.SupportSQLiteDatabase

val MIGRATION_1_2: Migration = object : Migration(1, 2) {
    override fun migrate(db: SupportSQLiteDatabase) {
        db.execSQL("ALTER TABLE tasks ADD COLUMN description TEXT NOT NULL DEFAULT ''")
    }
}
```
</details>

## Check yourself
1. Why does the repository fetch before it deletes? <details><summary>Answer</summary>A failed fetch must leave the existing cache untouched; the replace itself is one transaction.</details>
2. Why are domain models not Room entities? <details><summary>Answer</summary>The domain must not depend on a library or on table layout.</details>
3. What goes wrong if you edit `version = 1` entities after release without a migration? <details><summary>Answer</summary>Installed apps have a database whose schema no longer matches; Room throws at open time.</details>
4. Predict: you remove `@Transaction` from `replaceTasks`. What can a screen observe? <details><summary>Answer</summary>A moment with an empty list between the delete and the insert (and a half-written list after a crash).</details>

## Common mistakes
| Symptom or error text | Cause | Fix |
|---|---|---|
| A Room build error naming an unknown column or table (typical) | A typo in a `@Query` | Match `@ColumnInfo` and `tableName` exactly |
| Room cannot create an implementation for `CacheDao` (typical) | The KSP dependency line is missing | Add `ksp(libs.room.compiler)` |
| A crash at start about the schema changing without a version bump (typical wording: Room cannot verify the data integrity) | An entity changed but `version` did not | Bump the version and add a migration; during development uninstall the app |
| The schema JSON is not written | `room.schemaLocation` is not set | Add the `ksp { arg(...) }` block |
| A Flow emits an empty list on every refresh | The replace was not in one transaction | Keep `@Transaction` on the replace functions |
| `Unresolved reference 'toRow'` (typical) | Missing import of the extension | Import `com.code101.tasks.data.local.toRow` |

## Best practice
Keep the database as the single source of truth for screens, expose `Flow`s, change several rows in one transaction, export the schema and migrate instead of editing shipped versions. Source: Room https://developer.android.com/training/data-storage/room and Offline-first apps https://developer.android.com/topic/architecture/data-layer/offline-first

## Going further
- Room migrations: https://developer.android.com/training/data-storage/room/migrating-db-versions
- The platform database that the API stores in: `capstones/platform/tutorials/phase-2-data/02-database-and-procedures.md`.

## Summary
- You designed three entities, a Flow-returning DAO and a database with exported schema.
- You made the database the source of truth and the repository the only writer.
- You replaced rows atomically and wrote a migration.

## Next lesson
08. WorkManager and an offline sync queue: writes that survive airplane mode and process death.

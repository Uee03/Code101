---
track: kotlin
level: 201
phase: 3
phase_name: offline-and-quality
lesson: 08
title: WorkManager and an offline sync queue
time: 90-120 min
prerequisites: [201-05, 201-06, 201-07]
versions: { workmanager: "2.12.0", androidx-hilt: "1.4.0", room: "2.8.5", hilt: "2.60.1" }
verified: 2026-12-07 on Windows 11, Gradle 9.6.0, JDK 25
source: source/kotlin/201-hero-to-super-hero/phase-3-offline-and-quality/08-workmanager-offline-sync/
assets: []
---

# 08. WorkManager and an offline sync queue


## What you will be able to do
- explain the outbox pattern: write the local change and a "to send" record in one transaction;
- drain the queue in order with idempotency keys, exponential backoff with jitter and a retryable/permanent split;
- schedule background sync with WorkManager and a Hilt worker, and say what WorkManager does *not* promise;
- show the pending count in an accessible banner and "waiting to sync" on a row.

## Recap
1. Why does `replaceTasks` run in one transaction? <details><summary>Answer</summary>Readers never see a half-replaced list, and a crash cannot leave one.</details>
2. Which problems from lesson 05 are retryable? <details><summary>Answer</summary>Network errors, 408, 5xx, and 429 after `Retry-After`.</details>

## Why it matters
A letter box: you drop a letter and walk away; the postal service delivers it later and does not deliver it twice. An **outbox** is that box inside the app. If creating a task needs a connection, the app would lose your work in a tunnel. Instead it writes the task and a small "send this" record **in the same database transaction**, shows the task at once marked "waiting to sync", and lets a background job deliver it whenever the network is back.

## What you will build
Adding a task now works offline. The row appears immediately with "Waiting to sync"; a banner says how many changes wait and offers **Sync now**; the queue drains in order with backoff when the server is unreachable; a refused change is *parked* and marked failed instead of retried forever.

```mermaid
sequenceDiagram
    autonumber
    actor U as User
    participant R as Repository
    participant D as Room
    participant W as SyncWorker
    participant A as Backend
    U->>R: add task "Buy milk" (offline)
    R->>D: one transaction: task row (pending) + outbox row
    D-->>U: list updates, "Waiting to sync", banner shows 1
    W->>D: network is back: next due outbox row
    W->>A: POST create task, Idempotency-Key = outbox id
    alt 201
        W->>D: transaction: delete local row, insert server row, delete outbox row
    else 5xx or network error
        W->>D: attempts + 1, next attempt later (backoff + jitter)
    else 4xx permanent
        W->>D: park: outbox failed, task sync_state failed
    end
```

## Before you start
- **Lessons:** 01 to 07 done. You work in the project `tasks-mini` (folder `Documents/code101/tasks-mini`) as it was at the end of [lesson 07](07-room.md) (its `code` folder in the source pack). If you did the optional exercise of lesson 07, undo it first (remove the `description` column from `TaskRow`, delete your `Migrations.kt` content, set `version = 1`) and uninstall the app from the emulator (long-press its icon > **App info > Uninstall**): this lesson's `MIGRATION_1_2` creates the outbox table instead. Time: about 90 to 120 minutes.
- **Tools:** the same as in lesson 07 ([table](07-room.md#before-you-start): Android Studio, JDK 17 or newer, Android SDK Platform 37 with an emulator and `adb`, Docker Desktop). Gradle downloads WorkManager 2.12.0 and AndroidX Hilt 1.4.0 the first time you sync after Step 1; you install nothing else.
- **Backend:** needed for *Run it*. If the stack from lesson 07 is not running, start it again: terminal in `<repo>\capstones\backend-python\source\phase-5-hardening\05-hardening\code` (macOS and Linux: `<repo>/capstones/...`), then `docker compose up -d --build --wait` (the `.env` file from lesson 07 is still there). Check with `curl.exe http://localhost:8000/health` (macOS and Linux: `curl`): the JSON says `"status"` is `ok`. After every emulator start run `adb reverse tcp:8180 tcp:8180`. Full steps, ports and the port-in-use fix: [lesson 07, Start the backend](07-room.md#start-the-backend). Stop it when done: `docker compose down -v --remove-orphans` in the same folder.
- **Source pack (optional):** https://github.com/Uee03/Code101 under `source/kotlin/201-hero-to-super-hero/phase-3-offline-and-quality/08-workmanager-offline-sync/` (**Code, Download ZIP**, or `git clone https://github.com/Uee03/Code101.git`). Every file you need is shown below.

**What changes in this lesson:** a few lines in `libs.versions.toml`, `app/build.gradle.kts` and `strings.xml` (Steps 1 and 8); replaced in full (select all, paste): the manifest, `TasksApplication.kt`, `Entities.kt`, `CacheDao.kt`, `TasksDatabase.kt`, `DatabaseModule.kt`, `TasksRepository.kt`, `OfflineFirstTasksRepository.kt`, `AppGraph.kt`, `TasksViewModel.kt`, `TasksScreen.kt`; new files: `Migrations.kt`, `RetryPolicy.kt`, `SyncScheduler.kt`, `SyncWorker.kt`, `SyncViewModel.kt`, `OfflineBanner.kt`. Every other file stays as in lesson 07.

New words: outbox, idempotency key, backoff, jitter, parked item, WorkManager, constraint, unique work, `HiltWorker`, `Configuration.Provider`.

## Steps

### Step 1. Libraries
1. In `gradle/libs.versions.toml`, `[versions]` block: add `work = "2.12.0"` after the `room` line:

**File: `gradle/libs.versions.toml`** (changed lines)
```toml
room = "2.8.5"
work = "2.12.0"
```
2. In the `[libraries]` block add three lines after the `room-compiler` line:
```toml
room-compiler = { module = "androidx.room:room-compiler", version.ref = "room" }
work = { module = "androidx.work:work-runtime-ktx", version.ref = "work" }
hilt-work = { module = "androidx.hilt:hilt-work", version.ref = "androidx-hilt" }
hilt-worker-compiler = { module = "androidx.hilt:hilt-compiler", version.ref = "androidx-hilt" }
```
3. In `app/build.gradle.kts`, inside `dependencies { ... }`, add three lines after `ksp(libs.room.compiler)`:

**File: `app/build.gradle.kts`** (changed lines)
```kotlin
    ksp(libs.room.compiler)
    implementation(libs.work)
    implementation(libs.hilt.work)
    ksp(libs.hilt.worker.compiler)
```
4. Click **Sync Now**. Expected: the sync ends without a red error. (The project does not compile yet: `SyncScheduler` and the other classes are added in the next steps.)

`hilt-work` lets Hilt create workers; its separate compiler (`androidx.hilt:hilt-compiler`) is the processor for `@HiltWorker`. (The Dagger compiler is already there.)

### Step 2. WorkManager must use Hilt's worker factory
Replace the whole content of the existing manifest:

**File: `app/src/main/AndroidManifest.xml`**
```xml
<?xml version="1.0" encoding="utf-8"?>
<manifest xmlns:android="http://schemas.android.com/apk/res/android"
    xmlns:tools="http://schemas.android.com/tools">
    <uses-permission android:name="android.permission.INTERNET" />
    <application
        android:name=".TasksApplication"
        android:allowBackup="false"
        android:dataExtractionRules="@xml/data_extraction_rules"
        android:usesCleartextTraffic="false"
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
        <provider
            android:name="androidx.startup.InitializationProvider"
            android:authorities="${applicationId}.androidx-startup"
            android:exported="false"
            tools:node="merge">
            <meta-data
                android:name="androidx.work.WorkManagerInitializer"
                tools:node="remove" />
        </provider>
    </application>
</manifest>
```
By default WorkManager starts itself with a generic worker factory, which cannot build a worker that needs injected constructor parameters. The `<provider>` block **removes** that automatic start-up entry (`tools:node="remove"`), so WorkManager starts on demand with the configuration from the `Application` below. If you forget, workers crash with "could not instantiate".

Replace the whole content of the existing `TasksApplication.kt` (in `app/src/main/kotlin/com/code101/tasks/`):

**File: `app/src/main/kotlin/com/code101/tasks/TasksApplication.kt`**
```kotlin
package com.code101.tasks

import android.app.Application
import androidx.hilt.work.HiltWorkerFactory
import androidx.work.Configuration
import com.code101.tasks.data.sync.SyncScheduler
import dagger.hilt.android.HiltAndroidApp
import javax.inject.Inject

@HiltAndroidApp
class TasksApplication : Application(), Configuration.Provider {
    @Inject lateinit var workerFactory: HiltWorkerFactory
    @Inject lateinit var scheduler: SyncScheduler

    override val workManagerConfiguration: Configuration
        get() = Configuration.Builder().setWorkerFactory(workerFactory).build()

    override fun onCreate() {
        super.onCreate()
        scheduler.schedulePeriodic()
    }
}
```

### Step 3. The outbox table and its migration
Replace the whole content of `Entities.kt`, `TasksDatabase.kt` and `DatabaseModule.kt` with the versions below, and create the new file `Migrations.kt` in the folder `data/local` (next to `Entities.kt`).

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

@Entity(
    tableName = "outbox",
    indices = [
        Index(value = ["id"], unique = true),
        Index(value = ["state", "next_attempt_at"]),
    ],
)
data class OutboxRow(
    @PrimaryKey(autoGenerate = true) val seq: Long = 0,
    val id: String,
    val kind: String,
    @ColumnInfo(name = "entity_id") val entityId: String,
    @ColumnInfo(name = "parent_id") val parentId: String,
    val payload: String,
    @ColumnInfo(name = "base_version") val baseVersion: Int?,
    val state: String,
    val attempts: Int,
    @ColumnInfo(name = "next_attempt_at") val nextAttemptAt: Long,
    val problem: String?,
    @ColumnInfo(name = "created_at") val createdAt: Long,
)

fun Team.toRow() = TeamRow(id, name, description, memberCount)

fun TeamRow.toDomain() = Team(id, name, description, memberCount)

fun Project.toRow() = ProjectRow(id, teamId, key, name)

fun ProjectRow.toDomain() = Project(id, teamId, key, name)

fun TaskItem.toRow() = TaskRow(id, projectId, title, status, version, syncState)

fun TaskRow.toDomain() = TaskItem(id, projectId, title, status, version, syncState)
```
- `seq` is SQLite's auto-increment key and defines **order**; `id` is a UUID with a unique index and doubles as the **Idempotency-Key** of the request. (SQLite cannot auto-generate a second integer next to a text primary key, so the number is the key and the UUID is a unique column.)
- `kind` says what to do (`create_task` here; lesson 10 adds `complete_task`); `entity_id` is the local row, `parent_id` the project; `payload` is JSON; `base_version` is the task version a later edit was based on (used by `If-Match` in lesson 10).
- `state` is `pending` or `failed` (parked); `attempts` and `next_attempt_at` drive the backoff.

**File: `app/src/main/kotlin/com/code101/tasks/data/local/Migrations.kt`**
```kotlin
package com.code101.tasks.data.local

import androidx.room.migration.Migration
import androidx.sqlite.db.SupportSQLiteDatabase

val MIGRATION_1_2: Migration = object : Migration(1, 2) {
    override fun migrate(db: SupportSQLiteDatabase) {
        db.execSQL(
            "CREATE TABLE IF NOT EXISTS `outbox` (" +
                "`seq` INTEGER PRIMARY KEY AUTOINCREMENT NOT NULL, " +
                "`id` TEXT NOT NULL, " +
                "`kind` TEXT NOT NULL, " +
                "`entity_id` TEXT NOT NULL, " +
                "`parent_id` TEXT NOT NULL, " +
                "`payload` TEXT NOT NULL, " +
                "`base_version` INTEGER, " +
                "`state` TEXT NOT NULL, " +
                "`attempts` INTEGER NOT NULL, " +
                "`next_attempt_at` INTEGER NOT NULL, " +
                "`problem` TEXT, " +
                "`created_at` INTEGER NOT NULL)",
        )
        db.execSQL("CREATE UNIQUE INDEX IF NOT EXISTS `index_outbox_id` ON `outbox` (`id`)")
        db.execSQL(
            "CREATE INDEX IF NOT EXISTS `index_outbox_state_next_attempt_at` " +
                "ON `outbox` (`state`, `next_attempt_at`)",
        )
    }
}
```
**This SQL must equal what Room generates.** After the first build open `app/schemas/.../2.json` and compare the `createSql` and the two index definitions with the strings above; Room refuses to open a migrated database whose table or index differs (nullability counts: `base_version` and `problem` have no `NOT NULL` because the Kotlin types are nullable).

**File: `app/src/main/kotlin/com/code101/tasks/data/local/TasksDatabase.kt`**
```kotlin
package com.code101.tasks.data.local

import androidx.room.Database
import androidx.room.RoomDatabase

@Database(
    entities = [TeamRow::class, ProjectRow::class, TaskRow::class, OutboxRow::class],
    version = 2,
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
import com.code101.tasks.data.local.MIGRATION_1_2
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
        Room.databaseBuilder(context, TasksDatabase::class.java, "tasks.db")
            .addMigrations(MIGRATION_1_2)
            .build()

    @Provides
    fun cacheDao(database: TasksDatabase): CacheDao = database.cacheDao()
}
```

### Step 4. The DAO: queue operations as transactions
Replace the whole content of `data/local/CacheDao.kt`:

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

    @Query("SELECT COUNT(*) FROM outbox WHERE state = 'pending'")
    abstract fun observePendingCount(): Flow<Int>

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

    @Query("DELETE FROM tasks WHERE project_id = :projectId AND sync_state = 'synced'")
    abstract suspend fun clearSyncedTasks(projectId: String)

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
        clearSyncedTasks(projectId)
        upsertTasks(rows)
    }

    @Insert
    abstract suspend fun insertOutbox(row: OutboxRow)

    @Query("SELECT * FROM outbox WHERE state = 'pending' AND next_attempt_at <= :now ORDER BY seq LIMIT 1")
    abstract suspend fun nextDue(now: Long): OutboxRow?

    @Query("DELETE FROM outbox WHERE id = :id")
    abstract suspend fun deleteOutbox(id: String)

    @Query("DELETE FROM tasks WHERE id = :id")
    abstract suspend fun deleteTask(id: String)

    @Query("UPDATE outbox SET attempts = :attempts, next_attempt_at = :nextAttemptAt WHERE id = :id")
    abstract suspend fun scheduleRetry(id: String, attempts: Int, nextAttemptAt: Long)

    @Query("UPDATE outbox SET state = 'failed', problem = :problem WHERE id = :id")
    abstract suspend fun parkOutbox(id: String, problem: String)

    @Query("UPDATE tasks SET sync_state = :state WHERE id = :id")
    abstract suspend fun setTaskSyncState(id: String, state: String)

    @Transaction
    open suspend fun queueCreate(task: TaskRow, outbox: OutboxRow) {
        upsertTasks(listOf(task))
        insertOutbox(outbox)
    }

    @Transaction
    open suspend fun completeCreate(outboxId: String, localId: String, server: TaskRow) {
        deleteTask(localId)
        upsertTasks(listOf(server))
        deleteOutbox(outboxId)
    }

    @Transaction
    open suspend fun park(outboxId: String, taskId: String, problem: String) {
        parkOutbox(outboxId, problem)
        setTaskSyncState(taskId, "failed")
    }
}
```
- A refresh now deletes only `sync_state = 'synced'` rows (`clearSyncedTasks`): a refresh must never wipe a task the server has not seen yet.
- `queueCreate` follows the core outbox rule: **the local change and the outbox row are written together or not at all.** Without that, a crash between them either loses the task or sends it twice.
- `nextDue` picks the oldest due row (`ORDER BY seq`): order per queue is preserved.
- `completeCreate` swaps the temporary local row for the server's row (the server assigns the real id) and removes the outbox row, atomically.

### Step 5. Retry rules in one place
Create the folder and file `data/sync/RetryPolicy.kt` (right-click `app/src/main/kotlin/com/code101/tasks/data`, **New > File**, type `sync/RetryPolicy.kt`):

**File: `app/src/main/kotlin/com/code101/tasks/data/sync/RetryPolicy.kt`**
```kotlin
package com.code101.tasks.data.sync

import kotlin.random.Random

object RetryPolicy {
    fun isRetryable(status: Int): Boolean = status == 408 || status == 425 || status == 429 || status in 500..599

    fun delayMillis(attempts: Int, retryAfterMillis: Long = 0, random: Random = Random.Default): Long {
        val base = minOf(30_000L * (1L shl minOf(attempts, 6)), 3_600_000L)
        return maxOf(base + random.nextLong(0, 1_000), retryAfterMillis)
    }
}
```
- **Retryable** failures can succeed later (server hiccup, rate limit); a **permanent** 4xx such as 422 will fail again with the same body, so retrying would only waste battery.
- **Backoff** doubles the wait: 60 s, 120 s, ... capped at one hour (`1L shl 6` is 64; `shl` shifts bits, so `1L shl n` is 2 to the power n). **Jitter** (up to one second of random extra) stops thousands of phones from retrying at the same instant after an outage.

### Step 6. The repository writes the queue and drains it
Replace the whole content of the interface file and of the repository (the project does not compile until `SyncScheduler` exists in Step 7; that is expected):

**File: `app/src/main/kotlin/com/code101/tasks/domain/repository/TasksRepository.kt`**
```kotlin
package com.code101.tasks.domain.repository

import com.code101.tasks.domain.model.Project
import com.code101.tasks.domain.model.TaskItem
import com.code101.tasks.domain.model.Team
import kotlinx.coroutines.flow.Flow

interface TasksRepository {
    val pendingCount: Flow<Int>

    fun teams(query: String): Flow<List<Team>>

    fun projects(teamId: String): Flow<List<Project>>

    fun tasks(projectId: String): Flow<List<TaskItem>>

    suspend fun refreshTeams()

    suspend fun refreshProjects(teamId: String)

    suspend fun refreshTasks(projectId: String)

    suspend fun addTask(projectId: String, title: String)

    suspend fun sync()
}
```
**File: `app/src/main/kotlin/com/code101/tasks/data/repository/OfflineFirstTasksRepository.kt`**
```kotlin
package com.code101.tasks.data.repository

import com.code101.tasks.data.local.CacheDao
import com.code101.tasks.data.local.OutboxRow
import com.code101.tasks.data.local.TaskRow
import com.code101.tasks.data.local.toDomain
import com.code101.tasks.data.local.toRow
import com.code101.tasks.data.remote.RemoteDataSource
import com.code101.tasks.data.remote.wireJson
import com.code101.tasks.data.sync.RetryPolicy
import com.code101.tasks.data.sync.SyncScheduler
import com.code101.tasks.domain.model.ApiFailure
import com.code101.tasks.domain.model.Project
import com.code101.tasks.domain.model.TaskItem
import com.code101.tasks.domain.model.Team
import com.code101.tasks.domain.repository.TasksRepository
import java.io.IOException
import java.util.UUID
import javax.inject.Inject
import kotlinx.coroutines.flow.Flow
import kotlinx.coroutines.flow.map
import kotlinx.coroutines.sync.Mutex
import kotlinx.coroutines.sync.withLock
import kotlinx.serialization.json.buildJsonObject
import kotlinx.serialization.json.jsonObject
import kotlinx.serialization.json.jsonPrimitive
import kotlinx.serialization.json.put

class OfflineFirstTasksRepository @Inject constructor(
    private val dao: CacheDao,
    private val remote: RemoteDataSource,
    private val scheduler: SyncScheduler,
) : TasksRepository {
    private val syncMutex = Mutex()

    override val pendingCount: Flow<Int> = dao.observePendingCount()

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
        val id = UUID.randomUUID().toString()
        val now = System.currentTimeMillis()
        dao.queueCreate(
            task = TaskRow(id, projectId, title, "todo", 0, "pending"),
            outbox = OutboxRow(
                id = id,
                kind = "create_task",
                entityId = id,
                parentId = projectId,
                payload = buildJsonObject { put("title", title) }.toString(),
                baseVersion = null,
                state = "pending",
                attempts = 0,
                nextAttemptAt = now,
                problem = null,
                createdAt = now,
            ),
        )
        scheduler.syncSoon()
    }

    override suspend fun sync() {
        syncMutex.withLock {
            while (true) {
                val row = dao.nextDue(System.currentTimeMillis()) ?: break
                try {
                    send(row)
                } catch (e: ApiFailure) {
                    if (RetryPolicy.isRetryable(e.problem.status)) {
                        retryLater(row, e.problem.retryAfterMillis)
                        break
                    }
                    dao.park(row.id, row.entityId, "${e.problem.status} ${e.problem.title}")
                } catch (e: IOException) {
                    retryLater(row, 0)
                    break
                }
            }
        }
    }

    private suspend fun send(row: OutboxRow) {
        when (row.kind) {
            "create_task" -> {
                val title = wireJson.parseToJsonElement(row.payload).jsonObject["title"]?.jsonPrimitive?.content.orEmpty()
                val created = remote.createTask(row.parentId, title, row.id)
                dao.completeCreate(row.id, row.entityId, created.toRow())
            }
            else -> dao.park(row.id, row.entityId, "unknown kind")
        }
    }

    private suspend fun retryLater(row: OutboxRow, retryAfterMillis: Long) {
        val attempts = row.attempts + 1
        val next = System.currentTimeMillis() + RetryPolicy.delayMillis(attempts, retryAfterMillis)
        dao.scheduleRetry(row.id, attempts, next)
    }
}
```
Read `sync()` as the "outbox processor":
- **One drain at a time** (`Mutex`): the worker, the "Sync now" button and any other caller share it, so two loops never send the same row.
- Take the next due row. Send it with the row id as `Idempotency-Key`: if the answer is lost and the row is sent again, the server **replays** the first result instead of creating a duplicate.
- Retryable failure: record the attempt and next time, then **stop** (`break`) so later rows do not overtake this one. A permanent failure parks this row and **continues** with the next.
- Premature success claims are impossible: the outbox row is deleted in the *same transaction* that stores the server's task.
- Known limit (stated honestly): if the app dies between the server answering and the transaction committing, the next attempt replays and the second answer commits; the idempotency key is what makes that safe.

### Step 7. WorkManager
Both files are new, in the folder `data/sync` you created in Step 5.

**File: `app/src/main/kotlin/com/code101/tasks/data/sync/SyncScheduler.kt`**
```kotlin
package com.code101.tasks.data.sync

import android.content.Context
import androidx.work.BackoffPolicy
import androidx.work.Constraints
import androidx.work.ExistingPeriodicWorkPolicy
import androidx.work.ExistingWorkPolicy
import androidx.work.NetworkType
import androidx.work.OneTimeWorkRequestBuilder
import androidx.work.PeriodicWorkRequestBuilder
import androidx.work.WorkManager
import dagger.hilt.android.qualifiers.ApplicationContext
import java.util.concurrent.TimeUnit
import javax.inject.Inject
import javax.inject.Singleton

@Singleton
class SyncScheduler @Inject constructor(
    @ApplicationContext private val context: Context,
) {
    private val constraints = Constraints.Builder()
        .setRequiredNetworkType(NetworkType.CONNECTED)
        .build()

    fun schedulePeriodic() {
        WorkManager.getInstance(context).enqueueUniquePeriodicWork(
            "tasks-periodic",
            ExistingPeriodicWorkPolicy.KEEP,
            PeriodicWorkRequestBuilder<SyncWorker>(15, TimeUnit.MINUTES)
                .setConstraints(constraints)
                .setBackoffCriteria(BackoffPolicy.EXPONENTIAL, 30, TimeUnit.SECONDS)
                .build(),
        )
    }

    fun syncSoon() {
        WorkManager.getInstance(context).enqueueUniqueWork(
            "tasks-sync",
            ExistingWorkPolicy.KEEP,
            OneTimeWorkRequestBuilder<SyncWorker>()
                .setConstraints(constraints)
                .setBackoffCriteria(BackoffPolicy.EXPONENTIAL, 30, TimeUnit.SECONDS)
                .build(),
        )
    }
}
```
**File: `app/src/main/kotlin/com/code101/tasks/data/sync/SyncWorker.kt`**
```kotlin
package com.code101.tasks.data.sync

import android.content.Context
import androidx.hilt.work.HiltWorker
import androidx.work.CoroutineWorker
import androidx.work.WorkerParameters
import com.code101.tasks.data.auth.AuthStateManager
import com.code101.tasks.domain.repository.SessionStatus
import com.code101.tasks.domain.repository.TasksRepository
import dagger.assisted.Assisted
import dagger.assisted.AssistedInject
import kotlinx.coroutines.CancellationException
import kotlinx.coroutines.flow.first

@HiltWorker
class SyncWorker @AssistedInject constructor(
    @Assisted context: Context,
    @Assisted parameters: WorkerParameters,
    private val repository: TasksRepository,
    private val auth: AuthStateManager,
) : CoroutineWorker(context, parameters) {
    override suspend fun doWork(): Result {
        if (auth.status.value == SessionStatus.Checking) auth.restore()
        if (auth.status.value != SessionStatus.SignedIn) return Result.success()
        return try {
            repository.sync()
            if (repository.pendingCount.first() > 0) Result.retry() else Result.success()
        } catch (e: CancellationException) {
            throw e
        } catch (e: Exception) {
            Result.retry()
        }
    }
}
```
- **Unique work** with `KEEP`: asking twice does not create two jobs; the name is the identity. `CONNECTED` is a **constraint**: WorkManager waits for a network.
- A worker may start when the app process was created only for it, so the session may still be `Checking`: the worker restores it first. Signed out means nothing to send (`Result.success()`); the queue is untouched and drains after the next sign-in.
- `Result.retry()` asks WorkManager to run again with its own exponential backoff (30 s here). Cancellation is rethrown, as in lesson 03.
- **What WorkManager does not promise.** The 15-minute period is a *minimum*, not a deadline; Doze, battery saver, app standby and force-stop can delay or stop background work. Treat background sync as "eventually, usually soon", and give the user **Sync now** for the immediate case.

### Step 8. Banner, ViewModel and screens
New files: `ui/sync/SyncViewModel.kt` (create the folder `sync` with **New > File** `sync/SyncViewModel.kt` under `ui`) and `ui/components/OfflineBanner.kt`. Replaced in full: `AppGraph.kt`, `TasksViewModel.kt`, `TasksScreen.kt`. Changed lines: `strings.xml`.

**File: `app/src/main/kotlin/com/code101/tasks/ui/sync/SyncViewModel.kt`**
```kotlin
package com.code101.tasks.ui.sync

import androidx.lifecycle.ViewModel
import androidx.lifecycle.viewModelScope
import com.code101.tasks.domain.model.ApiFailure
import com.code101.tasks.domain.repository.TasksRepository
import dagger.hilt.android.lifecycle.HiltViewModel
import java.io.IOException
import javax.inject.Inject
import kotlinx.coroutines.flow.SharingStarted
import kotlinx.coroutines.flow.StateFlow
import kotlinx.coroutines.flow.stateIn
import kotlinx.coroutines.launch

@HiltViewModel
class SyncViewModel @Inject constructor(
    private val repository: TasksRepository,
) : ViewModel() {
    val pendingCount: StateFlow<Int> = repository.pendingCount.stateIn(
        scope = viewModelScope,
        started = SharingStarted.WhileSubscribed(5_000),
        initialValue = 0,
    )

    fun syncNow() {
        viewModelScope.launch {
            try {
                repository.sync()
            } catch (e: ApiFailure) {
                // The row stays in the queue and is retried with backoff.
            } catch (e: IOException) {
                // Offline: the queue keeps the work.
            }
        }
    }
}
```
**File: `app/src/main/kotlin/com/code101/tasks/ui/components/OfflineBanner.kt`**
```kotlin
package com.code101.tasks.ui.components

import androidx.compose.foundation.layout.Row
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.layout.statusBarsPadding
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.Surface
import androidx.compose.material3.Text
import androidx.compose.material3.TextButton
import androidx.compose.runtime.Composable
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.res.stringResource
import androidx.compose.ui.semantics.LiveRegionMode
import androidx.compose.ui.semantics.liveRegion
import androidx.compose.ui.semantics.semantics
import androidx.compose.ui.unit.dp
import com.code101.tasks.R

@Composable
fun OfflineBanner(
    pendingCount: Int,
    onSyncNow: () -> Unit,
    modifier: Modifier = Modifier,
) {
    if (pendingCount > 0) {
        Surface(
            color = MaterialTheme.colorScheme.secondaryContainer,
            modifier = modifier
                .fillMaxWidth()
                .statusBarsPadding()
                .semantics { liveRegion = LiveRegionMode.Polite },
        ) {
            Row(
                modifier = Modifier.padding(horizontal = 16.dp, vertical = 8.dp),
                verticalAlignment = Alignment.CenterVertically,
            ) {
                Text(
                    text = stringResource(R.string.pending_banner, pendingCount),
                    modifier = Modifier.weight(1f),
                )
                TextButton(onClick = onSyncNow) {
                    Text(stringResource(R.string.sync_now))
                }
            }
        }
    }
}
```
The banner is a **polite live region**: TalkBack announces a change in the count without stealing focus. It is not a screen; it sits above the navigation host so every screen shares it.

**File: `app/src/main/kotlin/com/code101/tasks/ui/navigation/AppGraph.kt`**
```kotlin
package com.code101.tasks.ui.navigation

import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.fillMaxSize
import androidx.compose.runtime.Composable
import androidx.compose.runtime.getValue
import androidx.compose.ui.Modifier
import androidx.hilt.lifecycle.viewmodel.compose.hiltViewModel
import androidx.lifecycle.compose.collectAsStateWithLifecycle
import androidx.navigation.compose.NavHost
import androidx.navigation.compose.composable
import androidx.navigation.compose.rememberNavController
import com.code101.tasks.ui.components.OfflineBanner
import com.code101.tasks.ui.projects.ProjectsScreen
import com.code101.tasks.ui.projects.ProjectsViewModel
import com.code101.tasks.ui.sync.SyncViewModel
import com.code101.tasks.ui.tasks.TasksScreen
import com.code101.tasks.ui.tasks.TasksViewModel
import com.code101.tasks.ui.teams.ConnectionViewModel
import com.code101.tasks.ui.teams.TeamsScreen
import com.code101.tasks.ui.teams.TeamsViewModel

@Composable
fun AppGraph(onSignOut: () -> Unit) {
    val navController = rememberNavController()
    val syncViewModel: SyncViewModel = hiltViewModel()
    val pendingCount by syncViewModel.pendingCount.collectAsStateWithLifecycle()

    Column(modifier = Modifier.fillMaxSize()) {
        OfflineBanner(pendingCount = pendingCount, onSyncNow = syncViewModel::syncNow)
        NavHost(
            navController = navController,
            startDestination = TeamsRoute,
            modifier = Modifier.weight(1f),
        ) {
            composable<TeamsRoute> {
                val viewModel: TeamsViewModel = hiltViewModel()
                val connectionViewModel: ConnectionViewModel = hiltViewModel()
                val state by viewModel.state.collectAsStateWithLifecycle()
                val connection by connectionViewModel.state.collectAsStateWithLifecycle()
                val searchText by viewModel.searchText.collectAsStateWithLifecycle()
                TeamsScreen(
                    state = state,
                    connection = connection,
                    searchText = searchText,
                    onSearchChange = viewModel::onSearchChange,
                    onCheckConnection = connectionViewModel::check,
                    onSignOut = onSignOut,
                    onRetry = viewModel::refresh,
                    onOpenTeam = { teamId -> navController.navigate(ProjectsRoute(teamId)) },
                )
            }
            composable<ProjectsRoute> {
                val viewModel: ProjectsViewModel = hiltViewModel()
                val state by viewModel.state.collectAsStateWithLifecycle()
                ProjectsScreen(
                    state = state,
                    onRetry = viewModel::refresh,
                    onOpenProject = { projectId -> navController.navigate(TasksRoute(projectId)) },
                    onBack = { navController.popBackStack() },
                )
            }
            composable<TasksRoute> {
                val viewModel: TasksViewModel = hiltViewModel()
                val state by viewModel.state.collectAsStateWithLifecycle()
                val titleError by viewModel.titleError.collectAsStateWithLifecycle()
                TasksScreen(
                    state = state,
                    events = viewModel.events,
                    titleError = titleError,
                    onTitleEdited = viewModel::clearTitleError,
                    onRetry = viewModel::refresh,
                    onAdd = viewModel::addTask,
                    onBack = { navController.popBackStack() },
                )
            }
        }
    }
}
```
**File: `app/src/main/kotlin/com/code101/tasks/ui/tasks/TasksViewModel.kt`**
```kotlin
package com.code101.tasks.ui.tasks

import androidx.lifecycle.SavedStateHandle
import androidx.lifecycle.ViewModel
import androidx.lifecycle.viewModelScope
import androidx.navigation.toRoute
import com.code101.tasks.R
import com.code101.tasks.domain.model.ApiFailure
import com.code101.tasks.domain.model.TaskItem
import com.code101.tasks.domain.repository.TasksRepository
import com.code101.tasks.ui.common.UiState
import com.code101.tasks.ui.common.failureMessage
import com.code101.tasks.ui.common.screenState
import com.code101.tasks.ui.navigation.TasksRoute
import dagger.hilt.android.lifecycle.HiltViewModel
import java.io.IOException
import javax.inject.Inject
import kotlinx.coroutines.channels.Channel
import kotlinx.coroutines.flow.Flow
import kotlinx.coroutines.flow.MutableStateFlow
import kotlinx.coroutines.flow.SharingStarted
import kotlinx.coroutines.flow.StateFlow
import kotlinx.coroutines.flow.asStateFlow
import kotlinx.coroutines.flow.combine
import kotlinx.coroutines.flow.receiveAsFlow
import kotlinx.coroutines.flow.stateIn
import kotlinx.coroutines.launch

sealed interface TasksEvent {
    data object Added : TasksEvent
    data class Message(val messageRes: Int) : TasksEvent
}

@HiltViewModel
class TasksViewModel @Inject constructor(
    private val repository: TasksRepository,
    savedStateHandle: SavedStateHandle,
) : ViewModel() {
    private val projectId = savedStateHandle.toRoute<TasksRoute>().projectId
    private val refreshed = MutableStateFlow(false)
    private val failure = MutableStateFlow<Int?>(null)
    private val eventChannel = Channel<TasksEvent>(Channel.BUFFERED)
    private val _titleError = MutableStateFlow<Int?>(null)

    val events: Flow<TasksEvent> = eventChannel.receiveAsFlow()
    val titleError: StateFlow<Int?> = _titleError.asStateFlow()

    val state: StateFlow<UiState<List<TaskItem>>> = combine(
        repository.tasks(projectId),
        refreshed,
        failure,
    ) { tasks, isRefreshed, failureRes ->
        screenState(tasks, isRefreshed, failureRes)
    }.stateIn(
        scope = viewModelScope,
        started = SharingStarted.WhileSubscribed(5_000),
        initialValue = UiState.Loading,
    )

    init {
        refresh()
    }

    fun refresh() {
        viewModelScope.launch {
            failure.value = null
            try {
                repository.refreshTasks(projectId)
            } catch (e: ApiFailure) {
                failure.value = failureMessage(e)
            } catch (e: IOException) {
                failure.value = failureMessage(e)
            } finally {
                refreshed.value = true
            }
        }
    }

    fun clearTitleError() {
        _titleError.value = null
    }

    fun addTask(title: String) {
        val clean = title.trim()
        if (clean.isEmpty() || clean.length > MAX_TITLE) {
            _titleError.value = R.string.error_title_invalid
            return
        }
        viewModelScope.launch {
            repository.addTask(projectId, clean)
            _titleError.value = null
            eventChannel.send(TasksEvent.Added)
        }
    }

    private companion object {
        const val MAX_TITLE = 200
    }
}
```
Because the write no longer waits for the server, the ViewModel validates the title **locally** with the contract's limit (1 to 200 characters) before queueing; the server remains the final judge, and a 422 later parks the row.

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
import androidx.compose.material3.SnackbarHost
import androidx.compose.material3.SnackbarHostState
import androidx.compose.material3.Text
import androidx.compose.runtime.Composable
import androidx.compose.runtime.LaunchedEffect
import androidx.compose.runtime.getValue
import androidx.compose.runtime.mutableStateOf
import androidx.compose.runtime.remember
import androidx.compose.runtime.saveable.rememberSaveable
import androidx.compose.runtime.setValue
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.platform.LocalContext
import androidx.compose.ui.res.stringResource
import androidx.compose.ui.unit.dp
import androidx.lifecycle.Lifecycle
import androidx.lifecycle.compose.LocalLifecycleOwner
import androidx.lifecycle.repeatOnLifecycle
import com.code101.tasks.R
import com.code101.tasks.domain.model.TaskItem
import com.code101.tasks.ui.common.UiState
import com.code101.tasks.ui.components.AppScaffold
import com.code101.tasks.ui.components.UiStateContent
import com.code101.tasks.ui.components.statusLabel
import kotlinx.coroutines.flow.Flow

@Composable
fun TasksScreen(
    state: UiState<List<TaskItem>>,
    events: Flow<TasksEvent>,
    titleError: Int?,
    onTitleEdited: () -> Unit,
    onRetry: () -> Unit,
    onAdd: (String) -> Unit,
    onBack: () -> Unit,
) {
    var draft by rememberSaveable { mutableStateOf("") }
    val snackbarHostState = remember { SnackbarHostState() }
    val lifecycleOwner = LocalLifecycleOwner.current
    val context = LocalContext.current
    val addedText = stringResource(R.string.task_added)

    LaunchedEffect(events, lifecycleOwner) {
        lifecycleOwner.lifecycle.repeatOnLifecycle(Lifecycle.State.STARTED) {
            events.collect { event ->
                val message = when (event) {
                    TasksEvent.Added -> addedText
                    is TasksEvent.Message -> context.getString(event.messageRes)
                }
                snackbarHostState.showSnackbar(message)
            }
        }
    }

    AppScaffold(
        titleRes = R.string.tasks,
        onBack = onBack,
        snackbarHost = { SnackbarHost(snackbarHostState) },
    ) { padding ->
        Column(
            modifier = Modifier
                .padding(padding)
                .padding(16.dp),
            verticalArrangement = Arrangement.spacedBy(12.dp),
        ) {
            Row(
                modifier = Modifier.fillMaxWidth(),
                verticalAlignment = Alignment.Top,
                horizontalArrangement = Arrangement.spacedBy(8.dp),
            ) {
                OutlinedTextField(
                    value = draft,
                    onValueChange = {
                        draft = it
                        onTitleEdited()
                    },
                    label = { Text(stringResource(R.string.new_task)) },
                    isError = titleError != null,
                    supportingText = {
                        if (titleError != null) Text(stringResource(titleError))
                    },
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
                                    when (task.syncState) {
                                        "pending" -> Text(stringResource(R.string.waiting_to_sync))
                                        "failed" -> Text(
                                            text = stringResource(R.string.sync_failed),
                                            color = MaterialTheme.colorScheme.error,
                                        )
                                    }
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
Sync state is shown in **words** ("Waiting to sync", an error colour plus text for a failure), never by colour alone.

**File: `app/src/main/res/values/strings.xml`** (insert these four lines right after the existing `problem_offline` line)
```xml
    <string name="pending_banner">%1$d changes are waiting to sync</string>
    <string name="sync_now">Sync now</string>
    <string name="waiting_to_sync">Waiting to sync</string>
    <string name="sync_failed">Could not be saved. The server refused this change.</string>
```
Predict before you run: you switch to airplane mode, add two tasks, then close the app completely. Which numbers does the banner show, and what happens when you reconnect and do **not** open the app?

## Run it
1. Build once: **Build > Make Project** (Ctrl+F9; macOS: Cmd+F9). Expected: the **Build** window ends without a red error. Typical failures: `Unresolved reference` on a class means a file from Steps 3 to 8 is missing or has the wrong package line; `Room cannot verify the data integrity` appears at *run* time if you skipped the uninstall in **Before you start**.
2. Make sure the backend runs and `adb reverse tcp:8180 tcp:8180` was run for this emulator start. Press the green **Run** button (Shift+F10; macOS: Ctrl+R) and sign in as `carol` / `carol-local-fake`.
3. Open Teams, **Mobile Team**, its project and its tasks. Turn on airplane mode on the emulator (swipe down from the top edge twice, tap the **Airplane mode** tile).
4. Type `Buy milk` in the **New task** field, press **Add**; then `Call Ana`, **Add**.
5. Expected (derived from the code): both tasks appear at once with "Waiting to sync"; the banner at the top reads "2 changes are waiting to sync" (lesson 09 fixes the wording for exactly one change).
6. Force-stop the app (**Settings > Apps > Tasks Mini > Force stop**) and open it again: the two tasks are still listed and the banner still shows 2.
7. Turn airplane mode off. WorkManager runs the job as soon as the network constraint is met, usually within moments; on a battery-saving phone it may take longer, and **Sync now** forces it. Expected: the banner disappears and both rows lose "Waiting to sync".
8. Check what the server holds: press Back once (Projects list) and open the project again; this refreshes from the server. Expected: exactly one `Buy milk` and one `Call Ana`, without a waiting note.
9. Optional: **View > Tool Windows > Logcat**, filter `okhttp`. The debug build logs one request line and one status line per call, for example `--> POST http://10.0.2.2:8000/v1/projects/.../tasks` followed by `<-- 201`; the `Authorization` header is never logged. The idempotency key travels in a header that this basic logging does not print.

### Optional: check the build from a terminal
Open a terminal in the project root `Documents/code101/tasks-mini` (Android Studio: **View > Tool Windows > Terminal**). Windows (PowerShell): `.\gradlew.bat assembleDebug --console=plain`. macOS and Linux: `./gradlew assembleDebug --console=plain`.

Expected output (typical), the end of it:
```text
> Task :app:assembleDebug

BUILD SUCCESSFUL in 1m 12s
```
The time and the number of tasks differ on your machine; the last lines must say **BUILD SUCCESSFUL**.

The generated client in `app/src/main/kotlin-generated` is not retyped in this lesson: it is the output of `openApiGenerate` from lesson 04, which explains how it is made and shows an excerpt.

## How it works
**The outbox pattern.** Two writes (the user's change and the intent to tell the server) must happen atomically; Room's `@Transaction` gives that. The worker later *reads the intent*, does the network call, and records the result atomically again. Every crash point leaves a state that can be resumed.

**At-least-once plus idempotency = effectively once.** The queue may send a request more than once (a crash after the server answered). The server remembers the `Idempotency-Key` and returns the first result for a repeat, so the visible effect is once.

**Order.** `ORDER BY seq` and `break` on a retryable failure keep operations in the order the user made them. A fuller app drains in order *per entity* (a comment depends on its task); this slice has one kind, so global order suffices.

**WorkManager vs the alternatives.**

| Option | Verdict |
|---|---|
| WorkManager (unique + constraints) | survives process death and reboot, honours the network constraint, standard for deferrable guaranteed work |
| `AlarmManager` | exact timing, but you rebuild persistence and constraints yourself |
| Foreground service | for user-visible long work; heavy and visible; not needed for a small queue |
| Plain coroutine in the app | dies with the process; fine for "Sync now", not for background delivery |

**Hilt workers.** `@HiltWorker` + `@AssistedInject` let a worker receive injected dependencies; the `@Assisted` parameters (`Context`, `WorkerParameters`) come from WorkManager. The factory is supplied through `Configuration.Provider`.

**Why this, not that (parked items).** A permanent failure is not deleted silently: the row stays visible as failed with its problem text, so the user (and later a "sync queue" screen) can retry or discard it. Dropping it would lose the user's work without telling them.

**Where to go next.** Lesson 09 makes the app accessible. Ideas for your own practice project: ordering per entity, merging edits into a pending create, 412 conflict handling and a sync queue screen (see Going further).

## Try it
1. **Guided:** the starter `RetryPolicy.kt` has two empty rules. Replace the content of your `RetryPolicy.kt` (from Step 5) with the starter below, then fill in the rules without looking at Step 5: 408, 425, 429 and every 5xx are retryable; the delay doubles from 30 seconds per attempt, is capped at one hour, has up to 1000 ms of jitter and is never shorter than `retryAfterMillis` (cap the shift at 6). Compare with the solution when done.

**File: `app/src/main/kotlin/com/code101/tasks/data/sync/RetryPolicy.kt`**
```kotlin
package com.code101.tasks.data.sync

import kotlin.random.Random

object RetryPolicy {
    // TODO: true for the statuses worth retrying: 408, 425, 429 and every 5xx
    fun isRetryable(status: Int): Boolean = false

    // TODO: exponential backoff: 30 seconds doubled for each attempt, capped at one hour,
    // plus up to 1000 ms of random jitter; never shorter than retryAfterMillis.
    // (Cap the shift at 6 so the number cannot overflow.)
    fun delayMillis(attempts: Int, retryAfterMillis: Long = 0, random: Random = Random.Default): Long = 0L
}
```
Expected: `isRetryable(503)` is `true`, `isRetryable(422)` is `false`; for attempts 1, 2, 3 the delay is about 60 s, 120 s, 240 s plus under a second.
2. **Change:** make the backoff cap 10 minutes instead of one hour. Which number changes, and what is the delay (without jitter) for attempt 6? <details><summary>Answer</summary>`3_600_000L` becomes `600_000L`; `30_000 * 64 = 1_920_000` is capped to 600 000 ms, so 10 minutes.</details>
3. **Stretch (optional):** add a `failedCount` flow to the DAO and show a second line in the banner for parked items with a **Discard** action. What must happen to the local task row when its outbox row is discarded?

<details><summary>Solution</summary>

**File: `app/src/main/kotlin/com/code101/tasks/data/sync/RetryPolicy.kt`**
```kotlin
package com.code101.tasks.data.sync

import kotlin.random.Random

object RetryPolicy {
    fun isRetryable(status: Int): Boolean = status == 408 || status == 425 || status == 429 || status in 500..599

    fun delayMillis(attempts: Int, retryAfterMillis: Long = 0, random: Random = Random.Default): Long {
        val base = minOf(30_000L * (1L shl minOf(attempts, 6)), 3_600_000L)
        return maxOf(base + random.nextLong(0, 1_000), retryAfterMillis)
    }
}
```
</details>

## Check yourself
1. Why are the task row and the outbox row written in one transaction? <details><summary>Answer</summary>So a crash cannot leave a task that is never sent, or a send for a task that does not exist.</details>
2. What makes sending the same row twice safe? <details><summary>Answer</summary>The `Idempotency-Key` (the outbox id): the server replays the first result.</details>
3. Why does a refresh delete only `synced` rows? <details><summary>Answer</summary>Pending rows exist only locally; deleting them would lose the user's work.</details>
4. Give two reasons a background sync may run later than 15 minutes. <details><summary>Answer</summary>Doze or battery saver, app standby buckets, force-stop, no network (the period is a minimum).</details>

## Common mistakes
| Symptom or error text | Cause | Fix |
|---|---|---|
| A crash that the worker class cannot be instantiated (typical) | The default WorkManager initializer was not removed, or `Configuration.Provider` is missing | Use the manifest `<provider>` block and implement the provider |
| Room refuses the migrated database (typical wording: Migration didn't properly handle) | The SQL in `MIGRATION_1_2` differs from the generated schema | Compare with `app/schemas/.../2.json` and fix |
| Duplicate tasks on the server | The idempotency key changes per attempt | Use the outbox row id as the key |
| The queue never drains although online | The user is signed out, or the row's retry time (`next_attempt_at`) is in the future after failed attempts | Sign in; or in **App Inspection > Database Inspector** set `next_attempt_at` of the row to `0`, then press **Sync now** |
| Pending tasks vanish after a refresh | `clearSyncedTasks` was replaced by a delete of all rows | Delete only `sync_state = 'synced'` |
| Hilt cannot create `SyncWorker` (typical) | Missing `ksp(libs.hilt.worker.compiler)` | Add it and rebuild |

## Best practice
Write the change and its outbox record in one transaction, send with idempotency keys, retry only retryable failures with backoff and jitter, park permanent ones visibly, and never promise background timing. Source: WorkManager https://developer.android.com/develop/background-work/background-tasks/persistent and Offline-first apps https://developer.android.com/topic/architecture/data-layer/offline-first

## Going further
- Offline-first practice project with an outbox: `capstones/_practice/P04-offline-first-field-service/` (its TDD fixes Flutter on the phone, so read its sync and conflict rules rather than its setup steps); the Flutter capstone's offline chapter (same contract, other stack): `capstones/mobile-flutter/tutorials/phase-4-offline/04-offline.md`.

## Summary
- You wrote a task and an outbox row atomically and showed the task immediately.
- You drained the queue in order with idempotency keys, backoff with jitter and a retryable/permanent split.
- You scheduled background work with a Hilt worker and an accurate expectation of its timing.
- You showed the pending count in a polite live region.

## Next lesson
09. Accessibility and performance basics: TalkBack, touch targets, large fonts and the first look at baseline profiles.

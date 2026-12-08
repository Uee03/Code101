---
track: kotlin
level: 201
phase: 3
phase_name: offline-and-quality
lesson: 10
title: "Project: a task app against the platform contract"
time: 120-150 min
prerequisites: [201-06, 201-08, 201-09]
versions: { agp: "9.5.1", gradle: "9.6.0", kotlin: "2.4.21", compose-bom: "2026.11.01", room: "2.8.5", workmanager: "2.12.0" }
verified: 2026-12-07 on Windows 11, Gradle 9.6.0, JDK 25
source: source/kotlin/201-hero-to-super-hero/phase-3-offline-and-quality/10-project-task-app/
assets: []
---

# 10. Project: a task app against the platform contract


## What you will be able to do
- finish an offline-first feature end to end: UI, ViewModel, repository, local database, outbox, API call;
- send a versioned change with `If-Match` and explain 412 and 428;
- build an account screen with a profile, a confirmed destructive action and sign-out;
- run a written manual test session of the whole app and know what a full client still adds.

## Recap
1. What does an outbox row store for a change made offline? <details><summary>Answer</summary>The kind, the entity id, the payload, the base version, the state and the retry timing, under an idempotency key.</details>
2. Why does the app show "Waiting to sync" as words? <details><summary>Answer</summary>State must never be shown by colour alone (lesson 09).</details>
3. Which class refreshes the access token, and how often at the same time? <details><summary>Answer</summary>`AuthStateManager`, one refresh at a time (single flight).</details>

## Why it matters
Every earlier lesson added one layer. A project is where the layers meet: one small feature must touch all of them in the right order, and you find out whether the architecture *helps* you or only looks neat. The feature here is "mark a task done". It looks tiny, but it needs a stored version, an `If-Match` header, an optimistic local change, a retry rule, a conflict rule and an accessible button. That is what most real mobile work looks like.

## What you will build
Tasks Mini now works against the platform contract (the backend and Keycloak of the platform):
- a **Mark done** button on each task, working offline (optimistic change, queued, sent with `If-Match: "<version>"`);
- an **Account** screen: name and e-mail from `GET /v1/me`, the number of changes waiting, **Delete offline data** (with a confirmation) and **Sign out**;
- a written manual test session (no automated tests: the course teaches no test lessons).

## Before you start
- **Lessons:** 01 to 09 done. You work in the project `tasks-mini` (folder `Documents/code101/tasks-mini`) as it was at the end of [lesson 09](09-accessibility-and-performance.md) (its `code` folder in the source pack). Time: 2 to 2.5 hours.
- **Tools:** the same as in [lesson 07](07-room.md#before-you-start) (Android Studio, JDK 17 or newer, an emulator with `adb`, Docker Desktop). No new library is added in this lesson. For manual row 7 you also need `python` (any 3.x; the helper script uses only the standard library: `python --version` prints a version) as in the backend-python README.
- **Backend:** the platform (API on port 8000, Keycloak realm `tasksteams` on port 8180) must run. Start it as in [lesson 07, Start the backend](07-room.md#start-the-backend): terminal in `<repo>\capstones\backend-python\source\phase-5-hardening\05-hardening\code` (macOS and Linux: `<repo>/capstones/...`), `docker compose up -d --build --wait` (the `.env` file from lesson 07 stays), check `curl.exe http://localhost:8000/health` (macOS and Linux: `curl ...`), and after every emulator start `adb reverse tcp:8180 tcp:8180`. Stop everything when you are completely done: `docker compose down -v --remove-orphans` in the same folder. The ASP.NET and Go backends start as in their READMEs; run one backend at a time. Seeded users (fake, local only): `carol` / `carol-local-fake` (used below), `alice` / `alice-local-fake`, `bob` / `bob-local-fake`.
- **Source pack (optional):** https://github.com/Uee03/Code101 under `source/kotlin/201-hero-to-super-hero/phase-3-offline-and-quality/10-project-task-app/` (**Code, Download ZIP**, or `git clone https://github.com/Uee03/Code101.git`). Every file you need is shown below.

**What changes in this lesson:** **new files:** `AccountRepository.kt`, `DefaultAccountRepository.kt`, `AccountViewModel.kt`, `AccountScreen.kt`; **replaced in full:** `TaskRow.kt`; **edited in a few places (each place is described in its step):** `Models.kt`, `TasksRepository.kt`, `CacheDao.kt`, `RemoteDataSource.kt`, `OfflineFirstTasksRepository.kt`, `RepositoryModule.kt`, `Routes.kt`, `AppGraph.kt`, `TeamsScreen.kt`, `TasksScreen.kt`, `TasksViewModel.kt`, `strings.xml`. Every other file stays as in lesson 09. The database stays at version 2.

New words: optimistic update, precondition, `If-Match`, ETag, 412 Precondition Failed, 428 Precondition Required, server wins, destructive action.

## Steps

### Step 1. Plan the slice before typing
Write the path of one tap on **Mark done**, top to bottom. It is the checklist for the next steps.
1. `TaskRow` button -> `TasksScreen.onComplete(taskId)` -> `TasksViewModel.completeTask`.
2. `TasksRepository.completeTask(taskId)` (domain interface).
3. `OfflineFirstTasksRepository`: read the row, refuse if it is not `synced` or already done, **in one transaction** mark it done + `pending` and insert an outbox row with `base_version`; ask the scheduler to sync.
4. `sync()` sends `complete_task`: `RemoteDataSource.completeTask(id, version)` -> `POST /v1/tasks/{id}/complete` with `If-Match: "<version>"`.
5. Success: the server's task (new version) replaces the local row and the outbox row is deleted. Failure: retry later (network, 408/425/429/5xx) or park (any other 4xx).

Predict: why can a task that is itself still waiting for its *create* not be completed yet? (Answer in Step 3.)

### Step 2. Domain: a profile and one new operation
1. Open `app/src/main/kotlin/com/code101/tasks/domain/model/Models.kt` and insert this class after the `Project` data class and before `data class TaskItem(`:

**File: `app/src/main/kotlin/com/code101/tasks/domain/model/Models.kt`** (added before `TaskItem`)
```kotlin
data class Profile(
    val displayName: String,
    val email: String,
)
```
2. Open `domain/repository/TasksRepository.kt` and insert this line (with a blank line above and below) between `suspend fun addTask(...)` and `suspend fun sync()`:

**File: `app/src/main/kotlin/com/code101/tasks/domain/repository/TasksRepository.kt`** (added before `sync()`)
```kotlin
    suspend fun completeTask(taskId: String)
```
3. Create the new file `AccountRepository.kt` in the same folder (right-click the folder, **New > File**):

**File: `app/src/main/kotlin/com/code101/tasks/domain/repository/AccountRepository.kt`**
```kotlin
package com.code101.tasks.domain.repository

import com.code101.tasks.domain.model.Profile

interface AccountRepository {
    suspend fun profile(): Profile

    suspend fun clearOfflineData()
}
```
The domain stays plain Kotlin: no Retrofit, no Room, no Android classes.

### Step 3. The local database: new queries
Open `app/src/main/kotlin/com/code101/tasks/data/local/CacheDao.kt` and make two edits.

1. **Replace** the existing `replaceTasks` function (the one that calls `clearSyncedTasks`) and **add** the three queries above it, so that this part of the class reads:

**File: `app/src/main/kotlin/com/code101/tasks/data/local/CacheDao.kt`** (changed regions)
```kotlin
    @Query("SELECT * FROM tasks WHERE id = :id")
    abstract suspend fun findTask(id: String): TaskRow?

    @Query("SELECT id FROM tasks WHERE project_id = :projectId AND sync_state = 'pending'")
    abstract suspend fun pendingTaskIds(projectId: String): List<String>

    @Query("UPDATE tasks SET status = 'done', sync_state = 'pending' WHERE id = :id")
    abstract suspend fun markDonePending(id: String)

    @Transaction
    open suspend fun replaceTasks(projectId: String, rows: List<TaskRow>) {
        val keep = pendingTaskIds(projectId).toSet()
        clearSyncedTasks(projectId)
        upsertTasks(rows.filter { it.id !in keep })
    }
```
2. **Insert** these two functions into the class right before the existing `park` function:
```kotlin
    @Transaction
    open suspend fun queueComplete(taskId: String, outbox: OutboxRow) {
        markDonePending(taskId)
        insertOutbox(outbox)
    }

    @Transaction
    open suspend fun completeUpdate(outboxId: String, server: TaskRow) {
        upsertTasks(listOf(server))
        deleteOutbox(outboxId)
    }
```
- No new table and no new column, so **the database stays at version 2**: the schema is unchanged and no migration is needed.
- `replaceTasks` now skips server rows for tasks that still have a pending change. Without it, a refresh would overwrite your optimistic "done" with the old server state and the task would flicker back.
- A task that is itself `pending` (its create has not been sent) has only a local id, and the server does not know it, so it cannot be completed yet: the button is hidden until the row is `synced`.

### Step 4. The remote call with `If-Match`
Open `app/src/main/kotlin/com/code101/tasks/data/remote/RemoteDataSource.kt`. (1) Add the import line below in the import block, in alphabetical position before `import com.code101.tasks.domain.model.Project`. (2) Add the two functions after `createTask(...)` and before the closing `}` of the class `RemoteDataSource` (line 81 in the finished file). `UUID` and `TaskItem` are already imported.

**File: `app/src/main/kotlin/com/code101/tasks/data/remote/RemoteDataSource.kt`** (changed regions)

Added import:
```kotlin
import com.code101.tasks.domain.model.Profile
```
Added at the end of the class:
```kotlin
    suspend fun completeTask(taskId: String, version: Int): TaskItem =
        tasksApi.completeTask(
            ifMatch = "\"$version\"",
            taskId = UUID.fromString(taskId),
        ).required().toDomain()

    suspend fun me(): Profile {
        val me = platformApi.getMe().required()
        return Profile(displayName = me.displayName, email = me.email)
    }
```
The contract defines the `ETag` as the quoted `version`, and `If-Match` must carry the quotes: `"3"`, not `3`. Missing header gives **428**, a stale version gives **412** (see `contract/openapi.yaml`). The generated `completeTask` takes the header as its first parameter, so you cannot forget it.

### Step 5. The repository: optimistic change and sending
Open `app/src/main/kotlin/com/code101/tasks/data/repository/OfflineFirstTasksRepository.kt`. (1) Insert `completeTask` into the class right before `override suspend fun sync()`. (2) In `private suspend fun send(row: OutboxRow)`, insert the `"complete_task"` branch between the `"create_task" -> { ... }` branch and the existing line `else -> dao.park(row.id, row.entityId, "unknown kind")` (that `else` line stays; it is repeated below only to show the position). All imports it needs (`OutboxRow`, `UUID`) are already there.

**File: `app/src/main/kotlin/com/code101/tasks/data/repository/OfflineFirstTasksRepository.kt`** (changed regions)

Added before `sync()`:
```kotlin
    override suspend fun completeTask(taskId: String) {
        val task = dao.findTask(taskId) ?: return
        if (task.syncState != "synced" || task.status == "done") return
        val now = System.currentTimeMillis()
        dao.queueComplete(
            taskId = taskId,
            outbox = OutboxRow(
                id = UUID.randomUUID().toString(),
                kind = "complete_task",
                entityId = taskId,
                parentId = task.projectId,
                payload = "{}",
                baseVersion = task.version,
                state = "pending",
                attempts = 0,
                nextAttemptAt = now,
                problem = null,
                createdAt = now,
            ),
        )
        scheduler.syncSoon()
    }
```
In `send(row)`, a new branch before the `else`:
```kotlin
            "complete_task" -> {
                val version = row.baseVersion
                if (version == null) {
                    dao.park(row.id, row.entityId, "missing version")
                } else {
                    val updated = remote.completeTask(row.entityId, version)
                    dao.completeUpdate(row.id, updated.toRow())
                }
            }
            else -> dao.park(row.id, row.entityId, "unknown kind")
```
- `baseVersion` is the version the user *saw* when they tapped. The server compares it with the current one: equal means the change is applied, different means 412 and someone else changed the task first.
- The existing `sync()` loop already handles the failures: retryable statuses and `IOException` back off and stop the loop, other 4xx statuses are **parked** (the outbox row is kept with the problem text, the task shows "Could not be saved").
- **Conflict policy: server wins.** After a 412 the row shows the failure text; the next refresh replaces it with the server's task, because only rows with a *pending* change are protected in `replaceTasks`. Letting the user choose (keep mine or theirs) is a product decision; the Flutter capstone has a conflict sheet for it (`capstones/mobile-flutter/tutorials/phase-4-offline/04-offline.md`).

### Step 6. The account repository
Create the new file `DefaultAccountRepository.kt` in the existing folder `data/repository`:

**File: `app/src/main/kotlin/com/code101/tasks/data/repository/DefaultAccountRepository.kt`**
```kotlin
package com.code101.tasks.data.repository

import com.code101.tasks.data.local.TasksDatabase
import com.code101.tasks.data.remote.RemoteDataSource
import com.code101.tasks.di.IoDispatcher
import com.code101.tasks.domain.model.Profile
import com.code101.tasks.domain.repository.AccountRepository
import javax.inject.Inject
import kotlinx.coroutines.CoroutineDispatcher
import kotlinx.coroutines.withContext

class DefaultAccountRepository @Inject constructor(
    private val remote: RemoteDataSource,
    private val database: TasksDatabase,
    @IoDispatcher private val io: CoroutineDispatcher,
) : AccountRepository {
    override suspend fun profile(): Profile = remote.me()

    override suspend fun clearOfflineData() {
        withContext(io) { database.clearAllTables() }
    }
}
```
`clearAllTables()` is blocking, so it runs on the injected IO dispatcher. It empties the cache **and the outbox**: that is why the screen asks for confirmation and shows how many changes are still waiting.

Now open `app/src/main/kotlin/com/code101/tasks/di/RepositoryModule.kt`: add the two imports anywhere in the import block and add the `@Binds` function inside the class `RepositoryModule`, after the existing `tasksRepository` function.

**File: `app/src/main/kotlin/com/code101/tasks/di/RepositoryModule.kt`** (changed regions)
```kotlin
import com.code101.tasks.data.repository.DefaultAccountRepository
import com.code101.tasks.domain.repository.AccountRepository
```
and inside the module class:
```kotlin
    @Binds
    @Singleton
    abstract fun accountRepository(impl: DefaultAccountRepository): AccountRepository
```

### Step 7. The account screen
Create the new folder and files `ui/account/AccountViewModel.kt` and `ui/account/AccountScreen.kt` (right-click `app/src/main/kotlin/com/code101/tasks/ui`, **New > File**, type `account/AccountViewModel.kt`; then the same for `account/AccountScreen.kt`).

**File: `app/src/main/kotlin/com/code101/tasks/ui/account/AccountViewModel.kt`**
```kotlin
package com.code101.tasks.ui.account

import androidx.lifecycle.ViewModel
import androidx.lifecycle.viewModelScope
import com.code101.tasks.R
import com.code101.tasks.domain.model.ApiFailure
import com.code101.tasks.domain.model.Profile
import com.code101.tasks.domain.repository.AccountRepository
import com.code101.tasks.domain.repository.TasksRepository
import com.code101.tasks.ui.common.UiState
import com.code101.tasks.ui.common.failureMessage
import dagger.hilt.android.lifecycle.HiltViewModel
import java.io.IOException
import javax.inject.Inject
import kotlinx.coroutines.flow.MutableStateFlow
import kotlinx.coroutines.flow.SharingStarted
import kotlinx.coroutines.flow.StateFlow
import kotlinx.coroutines.flow.asStateFlow
import kotlinx.coroutines.flow.stateIn
import kotlinx.coroutines.launch

@HiltViewModel
class AccountViewModel @Inject constructor(
    private val account: AccountRepository,
    tasks: TasksRepository,
) : ViewModel() {
    private val _profile = MutableStateFlow<UiState<Profile>>(UiState.Loading)
    val profile: StateFlow<UiState<Profile>> = _profile.asStateFlow()

    private val _deleted = MutableStateFlow(false)
    val deleted: StateFlow<Boolean> = _deleted.asStateFlow()

    val pendingCount: StateFlow<Int> = tasks.pendingCount.stateIn(
        scope = viewModelScope,
        started = SharingStarted.WhileSubscribed(5_000),
        initialValue = 0,
    )

    init {
        load()
    }

    fun load() {
        viewModelScope.launch {
            _profile.value = UiState.Loading
            _profile.value = try {
                UiState.Success(account.profile())
            } catch (e: ApiFailure) {
                UiState.Failure(failureMessage(e))
            } catch (e: IOException) {
                UiState.Failure(R.string.problem_offline)
            }
        }
    }

    fun deleteOfflineData() {
        viewModelScope.launch {
            account.clearOfflineData()
            _deleted.value = true
        }
    }
}
```
**File: `app/src/main/kotlin/com/code101/tasks/ui/account/AccountScreen.kt`**
```kotlin
package com.code101.tasks.ui.account

import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.padding
import androidx.compose.material3.AlertDialog
import androidx.compose.material3.Button
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.OutlinedButton
import androidx.compose.material3.Text
import androidx.compose.material3.TextButton
import androidx.compose.runtime.Composable
import androidx.compose.runtime.getValue
import androidx.compose.runtime.mutableStateOf
import androidx.compose.runtime.saveable.rememberSaveable
import androidx.compose.runtime.setValue
import androidx.compose.ui.Modifier
import androidx.compose.ui.res.pluralStringResource
import androidx.compose.ui.res.stringResource
import androidx.compose.ui.semantics.LiveRegionMode
import androidx.compose.ui.semantics.liveRegion
import androidx.compose.ui.semantics.semantics
import androidx.compose.ui.unit.dp
import com.code101.tasks.R
import com.code101.tasks.domain.model.Profile
import com.code101.tasks.ui.common.UiState
import com.code101.tasks.ui.components.AppScaffold
import com.code101.tasks.ui.components.UiStateContent

@Composable
fun AccountScreen(
    profile: UiState<Profile>,
    pendingCount: Int,
    deleted: Boolean,
    onRetry: () -> Unit,
    onDeleteOfflineData: () -> Unit,
    onSignOut: () -> Unit,
    onBack: () -> Unit,
) {
    var confirming by rememberSaveable { mutableStateOf(false) }

    AppScaffold(titleRes = R.string.account, onBack = onBack) { padding ->
        Column(
            modifier = Modifier
                .padding(padding)
                .padding(16.dp),
            verticalArrangement = Arrangement.spacedBy(16.dp),
        ) {
            UiStateContent(state = profile, onRetry = onRetry) { person ->
                Column(verticalArrangement = Arrangement.spacedBy(4.dp)) {
                    Text(stringResource(R.string.signed_in_as))
                    Text(person.displayName, style = MaterialTheme.typography.titleLarge)
                    Text(person.email)
                }
            }
            Text(stringResource(R.string.offline_data), style = MaterialTheme.typography.titleMedium)
            Text(
                if (pendingCount > 0) {
                    pluralStringResource(R.plurals.pending_banner, pendingCount, pendingCount)
                } else {
                    stringResource(R.string.nothing_pending)
                },
            )
            OutlinedButton(onClick = { confirming = true }) {
                Text(stringResource(R.string.delete_offline_data))
            }
            if (deleted) {
                Text(
                    text = stringResource(R.string.offline_deleted),
                    modifier = Modifier.semantics { liveRegion = LiveRegionMode.Polite },
                )
            }
            Button(onClick = onSignOut) {
                Text(stringResource(R.string.sign_out))
            }
        }
    }

    if (confirming) {
        AlertDialog(
            onDismissRequest = { confirming = false },
            title = { Text(stringResource(R.string.delete_confirm_title)) },
            text = { Text(stringResource(R.string.delete_confirm_body)) },
            confirmButton = {
                TextButton(
                    onClick = {
                        confirming = false
                        onDeleteOfflineData()
                    },
                ) {
                    Text(stringResource(R.string.delete))
                }
            },
            dismissButton = {
                TextButton(onClick = { confirming = false }) {
                    Text(stringResource(R.string.cancel))
                }
            },
        )
    }
}
```
- `confirming` is `rememberSaveable`, so the dialog survives rotation.
- The dialog says what is lost, and the button label says what it does ("Delete", not "OK").
- Sign out is passed in from `AppGraph`: the screen does not know about Intents or AppAuth (lesson 06).

### Step 8. The task row and screen: the button
Replace the whole content of the existing `TaskRow.kt` (from lesson 09) with the version below.

**File: `app/src/main/kotlin/com/code101/tasks/ui/tasks/TaskRow.kt`** (replaces the lesson 09 file)
```kotlin
package com.code101.tasks.ui.tasks

import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.heightIn
import androidx.compose.foundation.layout.padding
import androidx.compose.material3.Card
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.Text
import androidx.compose.material3.TextButton
import androidx.compose.runtime.Composable
import androidx.compose.ui.Modifier
import androidx.compose.ui.res.stringResource
import androidx.compose.ui.semantics.contentDescription
import androidx.compose.ui.semantics.semantics
import androidx.compose.ui.unit.dp
import com.code101.tasks.R
import com.code101.tasks.domain.model.TaskItem
import com.code101.tasks.ui.components.statusLabel

@Composable
fun TaskRow(task: TaskItem, onComplete: () -> Unit, modifier: Modifier = Modifier) {
    val canComplete = task.status != "done" &&
        task.status != "cancelled" &&
        task.syncState == "synced"
    Card(modifier = modifier.fillMaxWidth()) {
        Column(
            modifier = Modifier
                .heightIn(min = 48.dp)
                .padding(16.dp),
        ) {
            Column(modifier = Modifier.semantics(mergeDescendants = true) { }) {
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
            if (canComplete) {
                val description = stringResource(R.string.mark_done_for, task.title)
                TextButton(
                    onClick = onComplete,
                    modifier = Modifier.semantics { contentDescription = description },
                ) {
                    Text(stringResource(R.string.mark_done))
                }
            }
        }
    }
}
```
- The merged texts are now in an **inner** column, and the button sits next to it: TalkBack reads the task as one item, then "Mark done: <title>" as a separate button (a descendant that is itself an interactive, merging node stays a separate stop; confirm with TalkBack in manual row 11).
- The description *starts with* the visible label ("Mark done"), so voice-control users who say what they see still match it. The title is added so a list of identical buttons is not ambiguous.
- Material 3 buttons keep a 48 dp minimum touch target.

Open `app/src/main/kotlin/com/code101/tasks/ui/tasks/TasksScreen.kt` and make two changes: (1) in the parameter list of `fun TasksScreen(`, insert the `onComplete` line between `onAdd` and `onBack`; (2) in the `LazyColumn` (line `items(tasks, key = { it.id }, contentType = { "task" }) { task ->`), **replace** the line `TaskRow(task)` with the line below.

**File: `app/src/main/kotlin/com/code101/tasks/ui/tasks/TasksScreen.kt`** (two changed regions)
```kotlin
    onAdd: (String) -> Unit,
    onComplete: (String) -> Unit,
    onBack: () -> Unit,
```
and in the lazy list:
```kotlin
                            TaskRow(task, onComplete = { onComplete(task.id) })
```
Open `TasksViewModel.kt` in the same folder and insert `completeTask` after the `addTask` function and before `private companion object`:

**File: `app/src/main/kotlin/com/code101/tasks/ui/tasks/TasksViewModel.kt`** (added before the `companion object`)
```kotlin
    fun completeTask(taskId: String) {
        viewModelScope.launch {
            repository.completeTask(taskId)
            eventChannel.send(TasksEvent.Message(R.string.task_marked_done))
        }
    }
```

### Step 9. Navigation and strings
1. Open `app/src/main/kotlin/com/code101/tasks/ui/navigation/Routes.kt` and insert this declaration after `data object TeamsRoute` and before the `@Serializable` line of `ProjectsRoute` (one blank line above and below):

**File: `app/src/main/kotlin/com/code101/tasks/ui/navigation/Routes.kt`** (added)
```kotlin
@Serializable
data object AccountRoute
```
2. Open `app/src/main/kotlin/com/code101/tasks/ui/navigation/AppGraph.kt` (changes a, b, c, d).

**File: `app/src/main/kotlin/com/code101/tasks/ui/navigation/AppGraph.kt`** (changed regions)

a. Add two imports to the import block (after `import androidx.navigation.compose.rememberNavController`):
```kotlin
import com.code101.tasks.ui.account.AccountScreen
import com.code101.tasks.ui.account.AccountViewModel
```
b. In `composable<TeamsRoute> { ... }`, in the `TeamsScreen(...)` call, **replace** the line `onSignOut = onSignOut,` with the `onOpenAccount` line (the line above it stays):
```kotlin
                    onCheckConnection = connectionViewModel::check,
                    onOpenAccount = { navController.navigate(AccountRoute) },
```
c. In `composable<TasksRoute> { ... }`, in the `TasksScreen(...)` call, **insert** the `onComplete` line between `onAdd = ...` and `onBack = ...`:
```kotlin
                    onAdd = viewModel::addTask,
                    onComplete = viewModel::completeTask,
                    onBack = { navController.popBackStack() },
```
d. Right after the `}` that closes `composable<TasksRoute> { ... }` and before the `}` that closes `NavHost(...) { ... }`, **insert** the whole new destination:
```kotlin
            composable<AccountRoute> {
                val viewModel: AccountViewModel = hiltViewModel()
                val profile by viewModel.profile.collectAsStateWithLifecycle()
                val pending by viewModel.pendingCount.collectAsStateWithLifecycle()
                val deleted by viewModel.deleted.collectAsStateWithLifecycle()
                AccountScreen(
                    profile = profile,
                    pendingCount = pending,
                    deleted = deleted,
                    onRetry = viewModel::load,
                    onDeleteOfflineData = viewModel::deleteOfflineData,
                    onSignOut = onSignOut,
                    onBack = { navController.popBackStack() },
                )
            }
```
3. Open `app/src/main/kotlin/com/code101/tasks/ui/teams/TeamsScreen.kt` and make two changes. (a) In the parameter list of `fun TeamsScreen(`, **replace** the line `onSignOut: () -> Unit,` with:

**File: `app/src/main/kotlin/com/code101/tasks/ui/teams/TeamsScreen.kt`** (two changed regions)
```kotlin
    onOpenAccount: () -> Unit,
```
(b) In the row with the connection buttons, **replace** the sign-out button (`TextButton(onClick = onSignOut) { Text(stringResource(R.string.sign_out)) }`, three lines) with:
```kotlin
                TextButton(onClick = onOpenAccount) {
                    Text(stringResource(R.string.account))
                }
```
4. Open `app/src/main/res/values/strings.xml` and insert these 13 lines directly after the existing `sign_out` line:

**File: `app/src/main/res/values/strings.xml`** (insert after the `sign_out` line)
```xml
    <string name="mark_done">Mark done</string>
    <string name="mark_done_for">Mark done: %1$s</string>
    <string name="task_marked_done">Marked done. It will sync when you are online.</string>
    <string name="account">Account</string>
    <string name="signed_in_as">Signed in as</string>
    <string name="offline_data">Offline data</string>
    <string name="nothing_pending">Everything is synced.</string>
    <string name="delete_offline_data">Delete offline data</string>
    <string name="delete_confirm_title">Delete offline data?</string>
    <string name="delete_confirm_body">Saved copies and any changes still waiting to sync are removed from this phone. This cannot be undone.</string>
    <string name="delete">Delete</string>
    <string name="cancel">Cancel</string>
    <string name="offline_deleted">Offline data deleted.</string>
```

Predict before you run: if you tap **Mark done** in airplane mode, what do you see immediately, and what do you see after you switch the network back on?

## Run it
Before the session: build with **Build > Make Project** (Ctrl+F9; macOS: Cmd+F9). Expected: no red error (typical failure: `Unresolved reference: completeTask` means a Step 2, 4 or 5 edit is missing; `Hilt ... AccountRepository cannot be provided` means the `@Binds` of Step 6 is missing). Start the backend and run `adb reverse tcp:8180 tcp:8180` as in **Before you start**, press the green **Run** button (Shift+F10; macOS: Ctrl+R) and sign in as `carol` / `carol-local-fake`.

Then run the manual session below. Write "pass" or what you saw next to each line. This session is your test: the course has no automated test lessons. Airplane mode on the emulator: swipe down from the top edge twice and tap the **Airplane mode** tile.

| # | Do | Expect (derived from the code) |
|---|----|------|
| 1 | Cold start (force-stop the app, open it), sign in if asked | The Teams list appears |
| 2 | Open **Mobile Team**, then its project | Lists load; rotating the emulator keeps the screen |
| 3 | Add a task online (type `Online task`, **Add**) | The snackbar says the task was added; the task shows "Waiting to sync" at first and "To do" after a short moment |
| 4 | Airplane mode on, add a task `Offline task` | Banner "1 change is waiting to sync"; the task shows "Waiting to sync" |
| 5 | Airplane mode still on, press **Mark done** on a task that shows no waiting note | Status becomes "Done" with "Waiting to sync"; its button disappears; snackbar "Marked done. It will sync when you are online."; banner "2 changes are waiting to sync" |
| 6 | Airplane mode off | Within a short time (press **Sync now** to force it) the banner disappears and both rows lose "Waiting to sync" |
| 7 | The conflict recipe below | The row shows "Could not be saved. The server refused this change." (412); after you leave the screen and open it again it shows the server's state |
| 8 | Teams screen, **Account** | Your name and e-mail under "Signed in as"; "Everything is synced." |
| 9 | **Delete offline data**, press **Cancel**; then again **Delete offline data** and confirm with **Delete** | Cancel changes nothing; Delete shows "Offline data deleted." and the cached lists are emptied (restart the app: Teams refills from the server) |
| 10 | **Sign out**, then force-stop and reopen the app | The Login screen, also after the restart (no session is restored) |
| 11 | Turn TalkBack on (see lesson 09), walk the Tasks screen | One stop per task, then a "Mark done: ..." button |

**Conflict recipe (row 7).** You make the server's version of a task newer than the version the app holds, then complete it in the app.
1. Open a terminal in the backend folder (`<repo>\capstones\backend-python\source\phase-5-hardening\05-hardening\code`) and list the teams: `python scripts/call.py GET /v1/teams --user carol`. Copy the `id` of "Mobile Team" from the JSON.
2. `python scripts/call.py GET /v1/teams/<teamId>/projects --user carol` and copy a project `id`.
3. `python scripts/call.py GET /v1/projects/<projectId>/tasks --user carol`. Pick a task that is not done; copy its `id` and its `version` (call it N).
4. In the app open that project's tasks (so the app holds version N).
5. In the terminal: `python scripts/call.py POST /v1/tasks/<taskId>/complete --user carol --if-match N`. Expected: status line `200` and the task with a version larger than N.
6. In the app press **Mark done** on the same task (the screen has not refreshed). Expected: the 412 outcome of row 7. If a step fails, `python scripts/call.py ...` prints the server's problem JSON; use its `status` and `title` to see why.

If any row fails, note the real message; do not edit the expectation to match.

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
**Why a version?** Two people edit the same task. Without a check, the second save silently overwrites the first ("lost update"). With **optimistic concurrency**, each save names the version it started from (`If-Match`); the server applies it only if that version is still current, otherwise it answers 412 and nothing is overwritten. The client must then decide what to do; here the server wins.

**Optimistic UI + outbox.** The UI changes at once (the user sees "Done"), the real change travels later. The outbox is the promise to deliver it; the `pending` text is the honest state in between.

**Why one transaction in `queueComplete`?** If the row were marked done and the app died before the outbox row was inserted, the task would claim a change that nothing will ever send. Both writes happen together or not at all.

**Why this, not that.**
| Choice | Alternative | Why |
|---|---|---|
| Send `base_version` stored at tap time | Read the current version when sending | The user's decision was based on what they saw; a newer version means a conflict, and silently using it would overwrite it |
| Server wins on 412 | Last write wins, or a merge dialog | Simple, safe and honest; a merge UI needs product rules |
| Hide the button until `synced` | Queue a complete after a create | A create's version is unknown until the server answers; chaining needs id mapping |
| `clearAllTables()` behind a confirmation | Silent wipe on sign out | The outbox may hold work the user has not delivered |

**Where this fails.** A 412 is also what you get when your own earlier request *succeeded* but the response was lost: the version moved. The app then shows a failure for a change that was in fact applied; the next refresh shows the truth. A stricter design compares the fetched task with the intended change before reporting a failure. Also, `clearAllTables()` does not remove the signed-in session or tokens: sign out for that.

**Where to go next.** A complete client adds all resource screens (teams, projects, tasks with filters, edit and delete), conflict screens, a release build and ship notes. The Flutter capstone `capstones/mobile-flutter` has exactly those screens against the same contract.

## Try it
1. **Guided:** move the "can this task be completed?" rule out of the UI. Create `TaskRules.kt` in the folder `app/src/main/kotlin/com/code101/tasks/domain/model` (right-click it, **New > File**) with the starter below, implement the TODO, then use `canComplete()` in `TaskRow.kt` instead of the local `val canComplete` (the solution shows the three edits).

**File (starter): `app/src/main/kotlin/com/code101/tasks/domain/model/TaskRules.kt`**
```kotlin
package com.code101.tasks.domain.model

fun TaskItem.canComplete(): Boolean {
    // TODO: true only when the status is not "done" or "cancelled" AND syncState is "synced"
    return false
}
```
Expected: the button shows for a synced "To do" task and not for a done, cancelled or waiting one.

2. **Change:** in the `AccountScreen`, show the app version (`BuildConfig.VERSION_NAME`) under the profile. Where would you read it so the composable stays free of Android classes?
3. **Stretch (optional):** add a **Reopen** button for done tasks. Which API do you call (see `TasksApi.updateTask` and `TaskUpdate`), which `If-Match` value, and which outbox `kind` string?

<details><summary>Solution</summary>

**File: `app/src/main/kotlin/com/code101/tasks/domain/model/TaskRules.kt`**
```kotlin
package com.code101.tasks.domain.model

fun TaskItem.canComplete(): Boolean =
    status != "done" && status != "cancelled" && syncState == "synced"
```
In `TaskRow.kt` add `import com.code101.tasks.domain.model.canComplete`, delete the local `val canComplete = ...` and write `if (task.canComplete()) {`.
</details>

## Check yourself
1. What happens if `If-Match` is missing, and what if it is stale? <details><summary>Answer</summary>428 Precondition Required, and 412 Precondition Failed.</details>
2. Why does `replaceTasks` skip rows with a pending change? <details><summary>Answer</summary>So a refresh does not overwrite the user's optimistic change before it is delivered.</details>
3. Why is the confirmation dialog needed for "Delete offline data"? <details><summary>Answer</summary>It also deletes the outbox: changes not yet delivered would be lost.</details>
4. Why does the schema version stay at 2? <details><summary>Answer</summary>No table or column changed; only new queries and a new `kind` value.</details>

## Common mistakes
| Symptom or error text | Cause | Fix |
|---|---|---|
| `428` on every complete (typical) | `If-Match` not sent | Use the generated `completeTask(ifMatch, taskId)`; check the header with the debug logging interceptor |
| `412` on the first try (typical) | Header sent without quotes (`3`) or an old version | Send `"\"$version\""` |
| The task flips back to "To do" after a refresh | `replaceTasks` did not protect pending rows | Keep the `pendingTaskIds` filter |
| `Cannot access database on the main thread` (typical) | `clearAllTables()` called on the main thread | Call it inside `withContext(io)` |
| Hilt error "AccountRepository cannot be provided" (typical) | The `@Binds` is missing from `RepositoryModule` | Add it and rebuild |
| The button appears on a task that is still waiting | The `syncState == "synced"` check is missing | Restore it in `canComplete` |

## Best practice
Make every user change a small, versioned, idempotent unit of work that is stored before it is sent, and say honestly in the UI what state it is in. Source: Android guidance on offline-first apps https://developer.android.com/topic/architecture/data-layer/offline-first and the HTTP semantics for conditional requests, RFC 9110 section 13 https://www.rfc-editor.org/rfc/rfc9110#name-conditional-requests

## Going further
- Build the rest of the Tasks and Teams client yourself against the platform contract; the offline-first spec `capstones/_practice/P04-offline-first-field-service/` is a good stretch goal for its sync and conflict rules (its TDD fixes Flutter on the phone, so its setup steps do not apply to Kotlin), and `capstones/mobile-flutter/README.md` is the reference mobile client for the same contract.
- Android app architecture recommendations: https://developer.android.com/topic/architecture/recommendations

## Summary
- You added one feature through every layer: UI, ViewModel, repository, Room, outbox and API.
- You sent a versioned change with `If-Match` and chose a conflict policy.
- You built an account screen with a confirmed destructive action and ran a written manual session.

## Next lesson
This is the last lesson of the Kotlin 201 level. Clean up: stop the backend with `docker compose down -v --remove-orphans` in the backend folder, and uninstall the app from the emulator if you no longer need it. To continue with the same contract, see the Flutter capstone `capstones/mobile-flutter`.

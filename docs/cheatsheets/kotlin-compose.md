# Kotlin and Jetpack Compose cheat sheet

> **Written for:** Kotlin 2.4.21 (Compose compiler and serialization plugins the same), AGP 9.5.1, Gradle 9.6.0, KSP 2.3.14, Compose BOM 2026.11.01, Activity Compose 1.13.0, Lifecycle 2.11.1, Navigation Compose 2.10.2, Hilt 2.60.1 / AndroidX Hilt 1.4.0, Room 2.8.5, WorkManager 2.12.0, DataStore 1.3.0, Retrofit 3.0.0, OkHttp 5.5.1, kotlinx coroutines 1.11.0, AppAuth 0.11.1. `compileSdk` 37, `targetSdk` 36, `minSdk` 26, JVM target 17. Official docs: [kotlinlang.org](https://kotlinlang.org/docs/home.html), [Compose](https://developer.android.com/develop/ui/compose), [Android Developers](https://developer.android.com/), [Kotlin coding conventions](https://kotlinlang.org/docs/coding-conventions.html).

## Kotlin in one screen

```kotlin
val name: String = "Ada"          // val = cannot be reassigned
var count = 0                      // var = can change
var nick: String? = null           // String? may be null
val len = nick?.length ?: 0        // ?. safe call, ?: Elvis default

data class Task(val id: Int, val title: String, val done: Boolean = false)
val open = tasks.filter { !it.done }.map { it.title }          // lambdas, `it`
val list = mutableListOf(1, 2); list.add(3)                    // listOf(...) is read-only

sealed interface UiState { data object Loading : UiState; data class Ready(val items: List<Task>) : UiState }
suspend fun load(): List<Task> = withContext(Dispatchers.IO) { api.tasks() }   // coroutine
```

## Compose

```kotlin
@Composable
fun Counter() {
    var n by rememberSaveable { mutableIntStateOf(0) }       // survives rotation
    Column(Modifier.padding(16.dp)) {
        Text("Clicked $n times")
        Button(onClick = { n++ }) { Text("Add") }
    }
}

LazyColumn { items(tasks, key = { it.id }) { TaskRow(it) } }    // long lists
```

| Need | Use |
|------|-----|
| State that redraws | `remember { mutableStateOf(...) }`, `mutableStateListOf()`; `rememberSaveable` to survive rotation |
| Layout | `Column`, `Row`, `Box`, `Scaffold`, `Modifier` (order matters) |
| Navigation | `NavHost(navController, startDestination = "list")` with `composable("task/{id}")` |
| Screen state holder | `ViewModel` exposing `StateFlow`; collect with `collectAsStateWithLifecycle()` |
| Side effect on enter | `LaunchedEffect(key) { ... }` |
| Injection | `@HiltViewModel` + `@Inject constructor(...)`, `hiltViewModel()` |
| Database | Room `@Entity`, `@Dao`, `Flow` queries; schema changes need a migration |
| Background sync | WorkManager `CoroutineWorker` |
| Sign-in | AppAuth in the system browser (PKCE); tokens in encrypted storage, never in logs |

## Common mistakes

> - **Nothing changes on screen**: use `mutableStateOf` / `mutableStateListOf` inside `remember`, not a plain `var`.
> - **`Unresolved reference 'R'`**: sync Gradle and check that `namespace` equals the package of your files.
> - **`Val cannot be reassigned`** / **`Unresolved reference 'add'`**: use `var` / `mutableListOf`.
> - **App closes when the button calls the network**: add `<uses-permission android:name="android.permission.INTERNET" />` to the manifest.
> - **Dagger error "cannot be provided without an `@Provides`"**: add a module with `@InstallIn(SingletonComponent::class)`.

**Learn it:** [Install and first program](../../tutorials/kotlin/101-zero-to-hero/phase-1-kotlin-basics/01-install-and-first-program.md), [Null safety](../../tutorials/kotlin/101-zero-to-hero/phase-1-kotlin-basics/02-variables-types-null-safety.md), [First Compose app](../../tutorials/kotlin/101-zero-to-hero/phase-2-compose-basics/05-first-compose-app.md), [State and recomposition](../../tutorials/kotlin/101-zero-to-hero/phase-2-compose-basics/07-state-and-recomposition.md), [ViewModel and StateFlow](../../tutorials/kotlin/101-zero-to-hero/phase-3-data-and-polish/09-viewmodel-and-stateflow.md), [Coroutines and HTTP](../../tutorials/kotlin/101-zero-to-hero/phase-3-data-and-polish/10-coroutines-and-http-api.md), [Hilt](../../tutorials/kotlin/201-hero-to-super-hero/phase-1-architecture/02-dependency-injection-hilt.md), [OIDC with AppAuth](../../tutorials/kotlin/201-hero-to-super-hero/phase-2-network-and-auth/06-oidc-pkce-appauth.md), [Room](../../tutorials/kotlin/201-hero-to-super-hero/phase-3-offline-and-quality/07-room.md). Terms: [Kotlin glossary](../../tutorials/kotlin/GLOSSARY.md).

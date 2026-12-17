# Saving data: best practices (Advanced)

Save and load game progress so that a crash, a bad edit or a game update never silently destroys a player's work.

> Status: compiles on Unity 6000.6.12f1 (batch mode) and the plain C# logic passed a 103-check smoke test there; not yet played in the Editor, not yet compiled on 6000.0. Targets Unity 6000.0 and newer. Packages: none (uses `JsonUtility` only).

Namespace and assembly: `Code101.Saving`. This page is modelled on the design of Pretzel's `data` package and the
SpaceInvaders `SaveService`, but the scripts are an independent, standalone implementation.

## What you get

| Script | What it does |
|--------|--------------|
| `SaveKey` | A save's identity: a validated file-safe name plus an optional slot (0 to 99). |
| `LoadResult<T>` with `LoadStatus` and `SaveErrorKind` | What a load found: `Ok`, `NotFound` or `Corrupt`, the value or the error, and whether the backup or a migration was used. |
| `SaveEnvelope` | The outer JSON object: `SchemaVersion`, `Payload` (your model as a JSON string), `SavedAtUtc`. |
| `SaveSchemaVersionAttribute` | `[SaveSchemaVersion(2)]` on a model class names its current schema. No attribute means version 1. |
| `ISaveMigration`, `SaveMigrations` | One upgrade step per version, and a registry that chains them. |
| `ISaveStore` | The storage boundary: `SaveAsync`, `LoadAsync`, `ExistsAsync`, `DeleteAsync` and a blocking `Save`. |
| `FileSaveStore` | JSON files under a folder: temp file, flush, replace, `.bak` copy, per-key write ordering, corruption detection. |
| `MemorySaveStore` | The same rules in memory, for tests. Lets you inject corrupt text. |
| `IDataTransform`, `ObfuscationDemoTransform` | Optional bytes-to-bytes hook. The demo (XOR + Base64) is **not secure**. |
| `SaveSlots<T>`, `SaveSlotInfo` | Numbered slots. The info file is written last and marks a slot complete. |
| `AutoSaveTrigger` | A MonoBehaviour that says *when* to save: interval, pause, focus loss, quit. |
| `ISaveService`, `SaveService`, `SaveCorruptException` | What game code uses. `LoadOrCreateAsync` creates a new object only for `NotFound` and throws for `Corrupt`. |
| `GameProgress`, `GameProgressV1`, `GameProgressV1ToV2Migration` | A sample model and a worked migration (`Score` renamed to `HighScore`). |
| `SaveDemo` | A small IMGUI panel to try everything. |
| `SavingDemoPanel`, `Editor/SavingDemoSceneBuilder` | The demo-scene panel (own `Code101Demo` folder, slots, corrupt and V1 buttons) and the Editor menu that builds the scene. |
| `SaveCodec` (internal) | Shared encode, decode and backup rules for both stores. |

## Why

**Where to keep what.** `PlayerPrefs` is for small settings (volume, last-used option). Unity documents that it is
stored in the platform registry or equivalent, unencrypted, and the Web player keeps at most 1 MB
([PlayerPrefs](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/PlayerPrefs.html)). Progress,
inventories and anything you need to migrate or back up belong in **files** under `Application.persistentDataPath`.
**Cloud saves** (a platform service or your own server) sit on top of local files: keep the local file as the
working copy and sync it. Never use a ScriptableObject as a save file: changes made to one in a built player are lost
when the session ends (see the ScriptableObjects e-book, p.20, and
[topic 02](../02-scriptable-objects/README.md)).

**Where on disk.** `Application.persistentDataPath` is a per-app folder that survives updates when the bundle
identifier stays the same. Typical places from the Unity docs: Windows
`%userprofile%\AppData\LocalLow\<company>\<product>`, Linux `~/.config/unity3d/<company>/<product>`, macOS
`~/Library/Application Support/...`, iOS the app's `Documents` folder, Android the app's external files folder,
Web a path inside the browser's IndexedDB file system, and **tvOS returns an empty string** (unsupported). Always build
paths with `Path.Combine`; relative paths do not mean "persistent folder" on every platform
([persistentDataPath](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/Application-persistentDataPath.html)).

**Format, honestly.**

| Format | Good for | Not good for |
|--------|----------|--------------|
| JSON (`JsonUtility`) | Readable files, easy migrations, easy debugging, diffs, support tickets. Used here. | Dictionaries, polymorphism, top-level arrays (see Common mistakes). For those, the Unity-registry **Newtonsoft Json** package (`com.unity.nuget.newtonsoft-json`) is the usual route; this topic does not depend on it. |
| Binary | Smaller or faster *only if you measure it* in a player build. | Debuggability. It is not a security feature. |
| "Encrypted" | Stopping casual editing with a text editor. | Stopping a determined player: the key ships inside the game. Treat it as obfuscation, **not anti-cheat**. Authority over money, ranking and anything competitive belongs on a server. |

**Never use `BinaryFormatter`.** Microsoft documents it as insecure for untrusted data and has been removing it from current .NET; a save file is untrusted input.

**Data model.** A save model is a plain `[Serializable]` class, not a MonoBehaviour or ScriptableObject
(see [topic 04](../04-serializable-vs-monobehaviour/README.md)). It has no scene references and no logic that depends on
the scene. **Field names are file keys**: rename `Score` to `HighScore` and every existing file loses that value.
Treat a rename like a database change: bump the schema version and write a migration.

**What can go wrong, and what we do about it.**

| Problem | Rule used here |
|---------|----------------|
| First run: no file | `LoadStatus.NotFound`. Only now is it right to create defaults. |
| File exists but is damaged | `LoadStatus.Corrupt`. Keep the file. Never overwrite it. Offer retry, restore or an explicit "start over". |
| Crash while writing | Write to a temp file, flush, then replace. The old file stays until the new one is complete. |
| Bad write that got through | Keep the previous good file as `.bak` and use it when the primary is malformed. |
| Update changed the model | Schema version plus migrations. A save from a newer build is reported, not downgraded. |
| Old backup vs new progress | A `.bak` is never used when the primary is readable but newer than the build. |
| Several saves racing | Tickets and a per-key lock: the newest snapshot wins. |
| App killed on mobile | Save on pause (last reliable point) with the blocking `Save`. |

## Install

1. Copy the whole `Scripts` folder of this topic into `Assets/Code101/Saving/`.
2. Wait for the compile. The assembly `Code101.Saving` appears. There are no packages to install.
3. If your own code lives in an assembly definition, add `Code101.Saving` to its **Assembly Definition References**.
   Code in the default `Assembly-CSharp` sees it automatically (`autoReferenced` is true).

## Set up

1. In the Hierarchy: **GameObject > Create Empty**. Name it `Saving`.
2. **Add Component > AutoSaveTrigger**. Defaults: Interval Seconds `60`, Minimum Gap Seconds `5`, Save On Pause,
   Save On Focus Loss and Save On Quit all ticked.
3. **Add Component > SaveDemo**. Drag the `AutoSaveTrigger` component from the same object into the **Auto Save** field.
   Leave **Save Name** as `progress` (lower-case letters, digits, `-`, `_` only).
4. Press **Play**. The panel shows the full file path, the values and a status line.
5. Optional: in **Edit > Project Settings > Player > Resolution and Presentation**, note **Run In Background**. When it
   is off, the Editor and standalone players send pause events when they lose focus
   ([OnApplicationPause](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/MonoBehaviour.OnApplicationPause.html)).

## Use it

Compose once at startup and keep the store; game code only sees `ISaveService`:

```csharp
string folder = Path.Combine(Application.persistentDataPath, "MyGame");
SaveMigrations migrations = new SaveMigrations()
    .Add<GameProgress>(new GameProgressV1ToV2Migration());
ISaveStore store = new FileSaveStore(folder, migrations);
ISaveService saves = new SaveService(store);
SaveKey key = new SaveKey("progress");
```

Load. `NotFound` gives a fresh object; `Corrupt` throws and leaves the file alone:

```csharp
try
{
    GameProgress progress = await saves.LoadOrCreateAsync<GameProgress>(key, destroyCancellationToken);
    progress.GamesPlayed += 1;
}
catch (SaveCorruptException ex)
{
    Debug.LogError(ex.Message);   // show a dialog: retry, restore, or start over (delete on purpose)
}
```

Save at a checkpoint (awaited), and on pause/quit (blocking):

```csharp
await saves.SaveAsync(key, progress, CancellationToken.None);   // serializes now, writes in the background
saves.Save(key, progress);                                      // returns after the file is written
```

Hook the trigger. Lifecycle reasons must use the blocking save:

```csharp
_autoSave.SaveRequested += reason =>
{
    if (AutoSaveTrigger.MustFinishSynchronously(reason)) { saves.Save(key, progress); }
};
```

Rename a field safely (schema 1 `Score` to schema 2 `HighScore`). Keep the old class frozen, add the step, bump the
attribute, register it:

```csharp
[Serializable] [SaveSchemaVersion(1)]
public sealed class GameProgressV1 { public int Score; public int GamesPlayed; }

[Serializable] [SaveSchemaVersion(2)]
public sealed class GameProgress { public int HighScore; public int GamesPlayed; }

public string Migrate(string payloadJson)   // inside GameProgressV1ToV2Migration (From 1, To 2)
{
    GameProgressV1 old = JsonUtility.FromJson<GameProgressV1>(payloadJson);
    return JsonUtility.ToJson(new GameProgress { HighScore = old.Score, GamesPlayed = old.GamesPlayed });
}
```

Slots with a "complete" marker:

```csharp
SaveSlots<GameProgress> slots = new SaveSlots<GameProgress>(store, "progress", maxSlots: 3);
int free = await slots.FindFreeSlotAsync();                       // -1 when full
await slots.SaveAsync(free, progress, "Chapter 2");               // data first, info last
IReadOnlyList<SaveSlotInfo> menu = await slots.ListInfosAsync();  // newest first, complete slots only
```

Test game logic without a disk. `Awaitable` implements `IEnumerator`, so a `[UnityTest]` can yield it
(this needs the Unity Test Framework package and a test assembly that references `Code101.Saving`):

```csharp
[UnityTest]
public IEnumerator Corrupt_primary_is_not_replaced_by_defaults()
{
    MemorySaveStore store = new();
    SaveKey key = new("progress");
    store.Save(key, new GameProgress { HighScore = 7 });
    store.Save(key, new GameProgress { HighScore = 9 });   // 7 is now the backup
    store.SetRawText(key, "{ broken");
    Awaitable<LoadResult<GameProgress>> load = store.LoadAsync<GameProgress>(key);
    yield return load;
    LoadResult<GameProgress> result = load.GetAwaiter().GetResult();
    Assert.IsTrue(result.RecoveredFromBackup);
    Assert.AreEqual(7, result.Value.HighScore);
}
```

(`GetResult()` is called only after the awaitable completed. Not run in Unity yet.)

### Optional: a data transform

`IDataTransform` takes and returns bytes. Pass one to `FileSaveStore` and every file is encoded after serialization and
decoded before parsing:

```csharp
IDataTransform transform = new ObfuscationDemoTransform("any-text");   // NOT secure
ISaveStore store = new FileSaveStore(folder, migrations, transform, ".sav");
```

`ObfuscationDemoTransform` XORs the bytes with a repeating key and writes Base64 text. Anyone with your build can read the
key, so it only prevents a casual look at the file. This topic ships **no AES code on purpose**: if you need real
cryptography, read the
[System.Security.Cryptography](https://learn.microsoft.com/dotnet/api/system.security.cryptography) documentation
and plan for key management (a key stored in the client can be extracted), authentication (detects edits, not rollback to
an older valid save) and what happens when a key is lost. Changing the transform, key or extension does **not** convert old
files: use a separate folder per format.

## How it works

**Envelope.** `JsonUtility` needs a fixed C# shape, so every file is the same small object whose `Payload` is your model
as a string. The file looks like this (the payload quotes are escaped because it is a string inside JSON):

```json
{"SchemaVersion":2,"Payload":"{\"HighScore\":120,\"GamesPlayed\":4}","SavedAtUtc":"2026-12-12T18:30:00.0000000Z"}
```

**Save pipeline (`FileSaveStore.SaveAsync`).**

1. On the calling thread: serialize the model to text, build the envelope, apply the optional transform, and take a
   per-key ticket. Serializing here means the background thread works on a snapshot; the `JsonUtility.ToJson` docs say
   not to change an object while the call is running.
2. `await Awaitable.BackgroundThreadAsync()`: continue on a thread-pool thread.
3. Wait for the key's `SemaphoreSlim`. If this call's ticket is older than a write that already finished, drop it.
4. Write `file.tmp`, flush it, then replace the real file. If a primary exists and is readable, `File.Replace` stores the
   old file as `file.bak`; if the primary is unreadable the backup is left alone (a corrupt file must not overwrite a good
   backup). If there is no primary, `File.Move`. If `File.Replace` throws `IOException` or `NotSupportedException`, copy
   the files instead (not atomic).
5. Release the lock, `await Awaitable.MainThreadAsync()`, and rethrow any failure on the main thread.

**Per-key ordering: why `SemaphoreSlim` plus tickets.** A `SemaphoreSlim(1,1)` per key guarantees one file operation at
a time for that key but does not promise first-in-first-out wake-up. The ticket (an `Interlocked.Increment` taken on the
calling thread, so call order equals ticket order for one thread) closes that gap: a write that arrives late with an older
ticket is skipped, so an older snapshot can never overwrite a newer one. A sequential queue per key would also work; the
semaphore is shorter, and the lock is only held on a background thread, never across a switch back to the main thread, so
the blocking `Save` on the main thread cannot deadlock against it. `Delete` takes a ticket too, so a delete beats earlier
pending saves. Locks are per store instance, not across processes: use one store per folder.

**Load pipeline.** Read the primary on a background thread (under the same lock), return to the main thread, decode there.
If the primary is **missing or malformed** (`InvalidData` or `TransformFailed`), read the `.bak` and try that. Result
rules:

| Primary | Backup | Result |
|---------|--------|--------|
| missing | missing | `NotFound` |
| good | not read | `Ok` |
| malformed | good | `Ok`, `RecoveredFromBackup = true` |
| malformed | malformed or missing | `Corrupt` (primary's error) |
| missing | good | `Ok`, `RecoveredFromBackup = true` |
| newer schema than the build | not read | `Corrupt`, `UnsupportedSchema`. **An older backup never replaces newer progress.** |
| migration missing or throws | not read | `Corrupt`, `MigrationFailed` |
| cannot be read (locked, permissions) | not read | `Corrupt`, `IoFailure` |

**Slots.** `SaveSlots<T>` saves the data under `slots/slot-N/<name>` and then a `SaveSlotInfo` under `<name>-info`. A menu
lists only slots whose info loads, so a slot whose data write never finished is invisible. Trade-off: when you *overwrite* an
existing slot and stop between the two writes, you keep the new data with the old info (a stale label). The info write
ignores cancellation, so a cancel cannot split the pair after the data is written.

**Autosave.** `AutoSaveTrigger` only decides when. Interval requests use `Time.unscaledTime`, so they keep running while
`Time.timeScale` is 0. `Minimum Gap` stops spam from interval and manual requests. Pause, focus loss and quit are never
dropped for the gap; two of them within 0.25 s count as one (the two events can arrive together).

**Which event is reliable.** Unity documents that iOS suspends rather than quits, so `OnApplicationQuit` is not called
there, that the Web player does not support it, and that on mobile the OS may end the app without calling it, so you
should treat every loss of focus as a possible exit
([OnApplicationQuit](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/MonoBehaviour.OnApplicationQuit.html)).
That is why pause and focus loss save too. In those handlers use the blocking `Save`: an async save may be cut off when the
process stops.

## Rules and numbers

| Setting | Default | Why |
|---------|---------|-----|
| Save name | `a-z 0-9 - _`, 1 to 64 chars | Lower case only: Windows and macOS ignore case in file names, Linux and Android do not. No dots or slashes, so a name cannot escape the folder. Windows device names (`con`, `prn`, `aux`, `nul`, `com1`-`com9`, `lpt1`-`lpt9`) are refused because Windows cannot create files with those names. |
| Slot | `-1` (none) or `0` to `99` | Keeps the folder tree small. `SaveSlots` takes 1 to 100 slots (default 3). |
| File extension | `.json` | Honest about content. Use another extension (and folder) when a transform is on. |
| Backup | `<file>.bak`, one generation | Cheap protection against one bad write. It is not version history. |
| Temp file | `<file>.tmp` | Overwritten by the next save; the loader never reads it. |
| Schema version | attribute, starts at 1 | Missing attribute means 1. Migrations are exactly one version each (`To = From + 1`). |
| Interval | 60 s | A guess: how much progress a player will accept losing. Measure on your game. |
| Minimum gap | 5 s | Stops manual and interval requests from piling up. |
| Lifecycle dedupe | 0.25 s | One blocking save for a pause and focus-loss pair. |
| Timestamps | UTC, ISO 8601 (`"O"`) | Sortable as text, so slot lists sort without parsing. |

## Demo scene

Menu: **Code101 > Demo Scenes > Saving Data**. It builds and opens `Assets/Code101/Saving/Demo/SavingDemo.unity` (folders
are created if missing; nothing is added to Build Settings). This needs the whole `Scripts` folder, including `Editor`.

The scene contains:

| GameObject | Components |
|------------|------------|
| `Main Camera` | `Camera` (orthographic, size 5, dark solid background, tag MainCamera), `AudioListener` |
| `SavingDemo` | `AutoSaveTrigger` (Interval Seconds `5`, Minimum Gap Seconds `0`), `SavingDemoPanel` (Auto Save assigned) |

`SavingDemoPanel` is used instead of `SaveDemo` here: it keeps its files in `persistentDataPath/Code101Demo`, so the demo
never touches the `Code101Saving` folder of `SaveDemo` or your game's saves. The panel shows the progress, the autosave
countdown, a status line (the last load or save result), the primary file's schema version and saved-at time, whether a
`.bak` exists, and the folder path.

In Play mode:

1. Press **Add score (+10)** and **Save now**. Press **Add score (+10)** and **Save now** again: the first file becomes
   the `.bak`, so the backup holds the earlier score. (Autosaves every 5 s also rotate the backup.)
2. Press **Corrupt save file on disk**, then **Load**. Expected: `Ok, RecoveredFromBackup` with the backup's score.
   If only one save exists there is no `.bak` and the status is `Corrupt (InvalidData)`; saving is switched off so
   the file is kept. **Delete save** clears that.
3. Press **Write old-schema (V1) file**, then **Load**. Expected: `Ok, WasMigrated` and High score `500`, Games played `3`.
   The file line still says schema 1 until you press **Save now**, after which it says schema 2.
4. Watch the countdown: every 5 seconds an interval request raises a save (`Saved (async) because of Interval`).
5. Press **Save slot 0/1/2** and then **List slots**: each saved slot is listed with its label, schema and time.
   **Load slot N** loads that slot's progress, or says the slot is empty.
6. **Open save folder** (Editor only) reveals the files.

Saving is off after **Corrupt** and **Write old-schema (V1) file** until a **Load** succeeds, so an autosave cannot
overwrite the file you are inspecting. `AutoSaveTrigger` also saves (blocking) on pause, focus loss and quit.

## Common mistakes

| Mistake | What goes wrong | Fix |
|---------|-----------------|-----|
| `LoadOrDefault` on every failure | A damaged file becomes a fresh game and the next save destroys the player's real data. | Handle `NotFound` and `Corrupt` separately. `LoadOrCreateAsync` throws for `Corrupt`. |
| Renaming a saved field | Old files load with that value at its default (`FromJson` keeps initializer values for missing fields). | Bump `[SaveSchemaVersion]`, freeze the old class, add a migration. |
| Using `[FormerlySerializedAs]` on save models | Code101 style forbids it: it hides a rename inside the code while files keep the old key. | An explicit, versioned migration. |
| Saving a MonoBehaviour, ScriptableObject or scene references | `JsonUtility` stores a scene object as an instance ID, valid only for the current session. | Plain data classes with ids or names. |
| Top-level array, `List<T>` or `Dictionary` | `JsonUtility` needs an object at the root and does not support dictionaries. | A wrapper class with `List<T>` fields; for dictionaries store two lists or use Newtonsoft. |
| Awaiting an async save in `OnApplicationQuit` or `OnDestroy` | The process may end first. | Blocking `Save` there. |
| `.Result` or `.Wait()` on a save | Blocks the main thread, and anything that needs the main thread to finish can never run. | Await it, or use the blocking `Save` on purpose. |
| Passing `destroyCancellationToken` to a save you already decided to make | The write is skipped if the object is destroyed before it starts. | Pass `CancellationToken.None` for saves. Use the destroy token for loads. |
| One model type saved, another type loaded | The envelope's version comes from the type; mismatches read garbage. | Always the same `T` for one `SaveKey`. |
| Editing the model but not the version | Old files look current and load with defaults. | Treat a saved-field change as a schema change. |
| Trusting `JsonUtility` to reject every damaged file | It is lenient: I have not confirmed that it rejects JSON cut off mid-file, so a hand-truncated file might load with partial values. The temp-and-replace write is what prevents truncation in normal use. | If you must detect hand edits or partial files, add a checksum or length field to the envelope (and remember it is not security). |
| "Encrypted, so it is safe" | The key is in the build. | Validate on a server for anything that matters. |
| Creating a new `FileSaveStore` per call | Per-key ordering is per instance, so two instances can race. | One store per folder, kept for the game's lifetime. |

## Performance and lifetime

- **Allocations.** Saving builds strings and byte arrays (model JSON, envelope JSON, UTF-8 bytes, plus the transform's
  output). That is fine at checkpoints and on an interval; do not save every frame. The Unity performance e-books
  ("Optimize your game performance for consoles and PCs", memory/GC section) warn about strings and JSON parsing in
  gameplay loops. Nothing here allocates per frame except what you do in `SaveDemo.OnGUI`, which is a demo.
  `AutoSaveTrigger.Update` reads `Time.unscaledTime` and compares floats; it allocates nothing.
- **Threads.** The Unity docs for `JsonUtility.ToJson` and `FromJson` state they can be called from background threads.
  This code still serializes and parses on the main thread: serialization needs a snapshot, and parsing on the main thread
  keeps the code simple. Moving large decodes into the background is possible. File reads, writes and the lock wait run on
  a thread-pool thread via `Awaitable.BackgroundThreadAsync`. A transform (`IDataTransform`) must be thread-safe and use no
  Unity objects, because `IsReadableEnvelope` calls it on a background thread.
- **Cancellation.** A token stops a save, load or delete that has **not started** (for example, still waiting for the lock).
  A write in progress finishes, so a file is never half-written because of a cancel. Cancelling a load throws
  `OperationCanceledException`.
- **Disposal.** `FileSaveStore` keeps one small `SemaphoreSlim` per key for its lifetime. It uses no wait handle, holds no
  native resource and is not disposed; the number of keys is bounded by your game. `AutoSaveTrigger` listeners must
  unsubscribe in `OnDisable`.
- **Durability, honestly.** The temp file is flushed (`FileStream.Flush(true)`) before it replaces the primary. That is
  better than writing in place, but this topic does **not** claim the write survives a power cut on every filesystem or
  that `File.Replace` is atomic on every platform. The fallback copy path is not atomic at all. The `.bak` file is the
  safety net, not a guarantee.
- **IL2CPP and code stripping.** `JsonUtility` uses Unity's own serializer, so a model that your code references normally
  needs no extra steps. Stripping matters for **reflection-based serializers** such as Newtonsoft: put `[Preserve]` on
  the model type and its constructor, or list the assembly or type in a `link.xml` file
  ([Managed code stripping](https://docs.unity3d.com/6000.0/Documentation/Manual/managed-code-stripping.html)), and test a
  build with stripping on. `SaveSchemaVersionAttribute` is read by reflection from `typeof(T)`; I have not tested whether
  an aggressive stripping level removes an attribute on a model that is otherwise unused. Test it in a stripped player.
- **Platforms not verified.** WebGL (no threads, files live in IndexedDB), tvOS (empty `persistentDataPath`) and consoles
  (own save APIs) need their own handling. Whether `Awaitable.BackgroundThreadAsync` behaves usefully on single-threaded
  platforms is not confirmed in the 6000.0 docs; test it before shipping there.

## Try it

About ten minutes. Expected results are derived from the code; none of this has been run in Unity yet.

0. **Quiet the triggers.** On `AutoSaveTrigger` set Interval Seconds to `600` and untick Save On Pause, Save On Focus Loss
   and Save On Quit. Otherwise leaving the window or stopping Play mode writes the file again and changes what you see in
   steps 2 to 4.
1. **Save a high score.** Press Play with the `Saving` object set up. Click **Add 10 to high score** three times, then
   **Save (async)**. The status shows `Saved (async).` In a file browser open the path shown in the panel. The file is JSON
   with `SchemaVersion` 2 and an escaped `Payload` containing `"HighScore":30`.
2. **Make a backup.** Click **Add 10 to high score** once more and **Save (async)** again. Beside the file there is now a
   `progress.json.bak` holding the previous version (`"HighScore":30`), and the main file holds 40.
3. **Corrupt the file by hand.** Stop Play mode. Open `progress.json` in a text editor, replace the whole content with
   `{ not json` and save. Press Play. The status shows `Loaded.` and the Console shows the warning *"was unreadable; the backup was used"*.
   The score is 30 (the backup's value). Saving again writes the new file and, because the corrupt primary is not copied,
   keeps the good `.bak` as it was.
4. **See the never-overwrite rule.** Stop Play. Corrupt **both** `progress.json` and `progress.json.bak` (replace the
   contents with the word `broken`). Press Play. The status shows the `SaveCorruptException` message, the Console logs the
   error, and the **Save** buttons are greyed out: the demo refuses to write over unreadable files. Click **Delete save and
   backup** to start over on purpose.
5. **Rename a field and migrate.** Click **Write an old schema 1 file (Score field)**: it writes an envelope with
   `SchemaVersion` 1 and `{"Score":500,"GamesPlayed":3}`. Click **Reload from disk**. The panel shows high score 500 and
   games played 3, and the Console logs that the save was migrated. Click **Save (async)** and open the file: it is now
   schema 2 with `HighScore`.
6. **Newer file.** Edit the `SchemaVersion` in the file to `3` and reload. The status reports `UnsupportedSchema`; the
   older backup is not used.
7. **Lifecycle.** Tick Save On Quit again, make a standalone build, click **Add 10**, then close the window without
   clicking Save. Run it again: the value is kept, because `Quit` raised a blocking save. On a phone, send the app to the background
   (pause) instead.

## With Pretzel

The tested version of these ideas is the Pretzel `data` package (`Packages/com.uee03.pretzel.data`) and the SpaceInvaders
example's `ISaveService`/`SaveService` in [Uee03/Pretzel](https://github.com/Uee03/Pretzel). What differs here:

- Pretzel's `DataIO` facade, `DataKey` (with folder roots) and `IDataStore` are replaced by `SaveKey` and `ISaveStore`;
  the shape of `LoadResult<T>` (Ok, NotFound, Corrupt, recovered-from-backup) is kept.
- Pretzel ships plain-text, binary and AES-256 + HMAC formats, Newtonsoft and `JsonUtility` serializers, key management
  and slot thumbnails. This topic ships only JSON through `JsonUtility`, an optional byte transform and no cryptography.
- Pretzel migrations are registered through its options object and a `[SchemaVersion]` attribute; here they are
  `SaveMigrations` and `[SaveSchemaVersion]`, one step per version.
- The same rules apply to both: never overwrite a corrupt file, a newer schema is reported instead of downgraded, an
  older backup never replaces newer progress, and pause/quit use a blocking save.

## Sources

- Unity e-book, *Create modular game architecture with ScriptableObjects (Unity 6)*: SO data is not a save file; dual
  serialization with JSON (pp.20 to 33); client-side protection is not a substitute for validation (p.33).
- Unity e-book, *Level up your code with design patterns and SOLID*: depend on interfaces at substitution boundaries,
  which is why `ISaveStore` and `ISaveService` exist and why `MemorySaveStore` makes testing possible.
- Unity e-book, *Optimize your game performance for consoles and PCs (Unity 6 edition)*: GC and allocation hygiene
  (strings, JSON parsing).
- Unity manual and scripting API (6000.0):
  [JsonUtility](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/JsonUtility.html),
  [FromJson](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/JsonUtility.FromJson.html),
  [ToJson](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/JsonUtility.ToJson.html),
  [Awaitable](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/Awaitable.html),
  [BackgroundThreadAsync](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/Awaitable.BackgroundThreadAsync.html),
  [MainThreadAsync](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/Awaitable.MainThreadAsync.html),
  [Application.persistentDataPath](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/Application-persistentDataPath.html),
  [PlayerPrefs](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/PlayerPrefs.html),
  [OnApplicationPause](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/MonoBehaviour.OnApplicationPause.html),
  [OnApplicationQuit](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/MonoBehaviour.OnApplicationQuit.html),
  [destroyCancellationToken](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/MonoBehaviour-destroyCancellationToken.html),
  [Managed code stripping](https://docs.unity3d.com/6000.0/Documentation/Manual/managed-code-stripping.html).
- .NET: [File.Replace](https://learn.microsoft.com/dotnet/api/system.io.file.replace),
  [SemaphoreSlim](https://learn.microsoft.com/dotnet/api/system.threading.semaphoreslim),
  [System.Security.Cryptography](https://learn.microsoft.com/dotnet/api/system.security.cryptography).
- Package: [Newtonsoft Json for Unity](https://docs.unity3d.com/Packages/com.unity.nuget.newtonsoft-json@3.2/manual/index.html).
- Design reference: Pretzel `data` package and SpaceInvaders `SaveService` ([Uee03/Pretzel](https://github.com/Uee03/Pretzel)).

Unconfirmed in the version-matched docs: how `File.Replace` (with a backup, and with `null`) behaves on each Unity platform
and scripting backend; `Awaitable.BackgroundThreadAsync` on WebGL; the stripping case above; and the exact exception type
`JsonUtility.FromJson` throws for malformed JSON (the code catches any exception for that call); whether it rejects
truncated JSON; that `Dictionary` is unsupported by the serializer (known from the serialization rules, not re-read here);
and whether `yield return` on an `Awaitable` inside a `[UnityTest]` behaves as the test snippet assumes.

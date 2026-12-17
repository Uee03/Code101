# Coroutines: use them correctly

A coroutine is a method the engine pauses and resumes over several frames. This page shows when that is the right tool,
when each `yield` resumes, how to stop a coroutine safely, and ships small helpers (a restartable slot, shared waits,
timers, a runner and a hit-flash done right) that avoid the usual traps.

> Status: compiles on Unity 6000.6.12f1 (batch mode) and the plain C# logic passed a 103-check smoke test there; not yet played in the Editor, not yet compiled on 6000.0. Targets Unity 6000.0 and newer. Packages: none (UniTask is only mentioned, never required).

## What you get

| Script | What it does |
|--------|--------------|
| `CoroutineSlot` | Plain C# class that owns one running coroutine on a host MonoBehaviour. `Restart(routine)` stops the previous one first, `Stop()`, `IsRunning`. |
| `Waits` | Static cache: `Waits.Seconds(duration)` (bounded cache of `WaitForSeconds`), `Waits.FixedUpdate`, `Waits.EndOfFrame`. |
| `TimeMode` | `Scaled` or `Unscaled`, used by the timer helpers. |
| `CoroutineTimers` | `DelayRoutine(seconds, onDone)`, `RepeatRoutine(interval, onTick, shouldStop)`, `WaitUntilOrTimeout(condition, seconds, onDone)`. |
| `CoroutineRunner` | Hidden persistent MonoBehaviour that runs coroutines for non-MonoBehaviour classes. `Run(routine)` and the owner-checked `Run(owner, routine)`. |
| `HitFlashCoroutine` | Sprite hit flash as a coroutine: restartable, restores the original colour, optional unscaled time. |
| `HitFlashAwaitable` | The same flash with `Awaitable` and `destroyCancellationToken` (`FlashAsync`). |
| `SlidingDoor` | The Try-it example: a door that slides open and closed and restarts on re-trigger. |
| `CoroutinesDemoPanel`, `CoroutinesDemoController` | Demo scene only: an on-screen button panel and the code behind its buttons. Not needed in a game. |
| `Editor/CoroutinesDemoSceneBuilder` | Editor menu **Code101 > Demo Scenes > Coroutines** that builds the demo scene by code (see Demo scene). |

## Why

Some work cannot finish in one frame: fade a sprite, wait half a second, open a door, wait for a scene to load. You can
count time in `Update`, or you can write the steps in order in one method and let Unity resume it. A coroutine is the
second option. It is a C# iterator method (return type `IEnumerator`, with `yield return` inside). Unity stores the
iterator, runs it up to the next `yield`, and runs it again later. **It is not a thread.** All code in a coroutine runs
on the main thread, so a slow loop inside one still freezes the game (Unity manual, "Write and run coroutines").

The price is that a coroutine hides state and lifetime. It has no return value, it can be started many times by
accident, it is stopped by things you may not expect, and every `StartCoroutine` allocates the iterator object. Most
coroutine bugs are not in the waiting; they are overlapping routines, wrong stop rules and values restored to the wrong
thing. The helpers on this page exist to make those bugs hard to write.

Choose by the job:

| Job | Use |
|-----|-----|
| A short timed effect, a few steps in order (flash, door, delay then spawn) | A coroutine, started through a `CoroutineSlot` |
| A cooldown or timer that is read every frame anyway (jump buffer, coyote time) | A float in `Update`: no allocation, easy to reset |
| Something that runs every frame for the whole life of the object | `Update` (the manual recommends it over a coroutine that never really waits) |
| Waiting for a result and using it, cancellation, awaiting an asset load | `Awaitable` in Unity 6 (`await Awaitable.NextFrameAsync(...)`) |
| Many awaitable features Unity lacks (`WhenAll`, timing control, tracking window) | The UniTask package (third party; see its own page). `Awaitable` is Unity's built-in coroutine equivalent |
| CPU-heavy work (path finding, big loops) | The Job System. A coroutine does not leave the main thread |

## Install

1. Copy the `Scripts` folder of this topic into your project, for example to `Assets/Code101/Coroutines/`.
2. Unity compiles `Scripts/Runtime/Code101.Coroutines.asmdef` into the assembly `Code101.Coroutines`
   (namespace `Code101.Coroutines`). If your game code uses asmdefs, add `Code101.Coroutines` to its references.
   Without asmdefs (the default `Assembly-CSharp`) nothing else is needed.
3. No package to install.

## Set up

1. In a 2D scene add a sprite (`GameObject > 2D Object > Sprites > Square`) and name it `Enemy`.
2. Add the component **Hit Flash Coroutine** to it (Add Component, type the name). The **Renderer** field fills
   itself on `Awake` if you leave it empty. Set **Flash Color** to red, **Duration** to `0.1`.
3. Give the sprite a non-white colour (the **Color** field on its Sprite Renderer, for example light blue). This is the
   point of the example: the flash must give you light blue back, not white.
4. Add a small script or a UI Button `On Click` that calls `HitFlashCoroutine.Flash`. Press it many times quickly in
   Play mode.
5. Repeat with **Hit Flash Awaitable** on a second sprite to compare the two versions.

## Use it

**When does a coroutine resume?** Checked against the 6000.0 manual page "Event function execution order": its
flowchart is an image, so the exact points below were read from the labels in that diagram and are drawn in this order
in one frame.

| Order in a frame | What runs | Coroutine and Awaitable resumes here |
|------------------|-----------|--------------------------------------|
| 1 | `FixedUpdate` (0, 1 or several times per frame), then the physics step and `OnTrigger*` / `OnCollision*` | `yield return new WaitForFixedUpdate()` and `Awaitable.FixedUpdateAsync` resume after this step |
| 2 | Input events, `OnMouse*` | |
| 3 | `Update` | `yield return null`, `WaitForSeconds`, `yield return StartCoroutine(...)` (nested), `Awaitable.NextFrameAsync`, and awaited .NET `Task` continuations |
| 4 | Animation update, then `LateUpdate` | |
| 5 | Rendering (`OnPreCull` ... `OnRenderObject`, `OnGUI`) | `WaitForEndOfFrame` and `Awaitable.EndOfFrameAsync` resume at the end of the frame, after rendering |

So code after `yield return null` runs after this frame's `Update` of every script but before `LateUpdate`. The diagram
does not draw `WaitUntil`, `WaitWhile`, `WaitForSecondsRealtime` or an `AsyncOperation`; the manual only says they
resume "when the condition is met" and does not give the phase `[verify]`. Do not rely on their order against `Update`.
Also from the manual: the order between resuming coroutines and resuming async code is not guaranteed.

**Start and stop one routine safely** with a `CoroutineSlot`:

```csharp
public sealed class Door : MonoBehaviour
{
    private CoroutineSlot _slot;

    private void Awake()
    {
        _slot = new CoroutineSlot(this);
    }

    private void OnDisable()
    {
        _slot.Stop();
    }

    public void Open()
    {
        _slot.Restart(SlideRoutine(1f));
    }

    private IEnumerator SlideRoutine(float target)
    {
        // ... move a little each frame, then: yield return null;
        yield break;
    }
}
```

`Restart` always stops the previous routine first, so pressing the button ten times leaves one routine, not ten.

**Why `StopCoroutine` needs the right handle.** The manual says the argument must be the same kind you started with:
a `Coroutine` handle if you stored the return value of `StartCoroutine`, or the same `IEnumerator` instance. Calling
`StopCoroutine(Fade())` with a freshly created iterator stops nothing, because it is a different object. And
`StopCoroutine(null)` throws a `NullReferenceException`, so check for null first. `CoroutineSlot` stores the handle and
does both for you.

**Shared waits:**

```csharp
yield return Waits.Seconds(0.5f);   // same object every time for 0.5 s
yield return Waits.FixedUpdate;
yield return Waits.EndOfFrame;
```

**Timers:**

```csharp
_slot.Restart(CoroutineTimers.DelayRoutine(2f, SpawnWave));
_slot.Restart(CoroutineTimers.RepeatRoutine(1f, Pulse, () => _isDead));
_slot.Restart(CoroutineTimers.WaitUntilOrTimeout(() => _door.IsOpen, 5f, opened => Debug.Log(opened)));
```

Pass `TimeMode.Unscaled` as the last argument to keep running while `Time.timeScale` is 0 (a pause menu, hit stop).

**A runner for classes that are not MonoBehaviours** (a plain C# service has no `StartCoroutine`):

```csharp
CoroutineRunner.Run(_player, SaveIconRoutine());              // _player is a MonoBehaviour; ends when it is destroyed
Coroutine handle = CoroutineRunner.Run(PollServerRoutine());  // belongs to the runner: you must stop it
CoroutineRunner.Stop(handle);
```

**Nested coroutines.** `yield return StartCoroutine(Child())` pauses the parent until the child ends. It is handy for
clarity, but the manual notes nested coroutines cost more memory than one flat routine. A plain
`foreach (...) yield return Child();` is not the same thing: this page does not confirm that Unity runs a yielded
`IEnumerator` as a nested coroutine `[verify]`, so use `StartCoroutine` for nesting.

**Awaitable (Unity 6).** The same wait written with async:

```csharp
private async Awaitable DelayThenSpawnAsync(CancellationToken cancellationToken)
{
    await Awaitable.WaitForSecondsAsync(2f, cancellationToken);
    Spawn();
}
// called from a MonoBehaviour: DelayThenSpawnAsync(destroyCancellationToken);
```

Cancelling a token passed to `WaitForSecondsAsync` throws `OperationCanceledException` out of the method; the code
after the `await` does not run (the script reference says so explicitly). `HitFlashAwaitable` shows where to catch it.

## Rules and numbers

| Rule or default | Value | Why |
|-----------------|-------|-----|
| Routines per effect | 1 (through a `CoroutineSlot`) | Each hit would otherwise start another coroutine that fights over the same value |
| Flash duration | 0.1 s | The value the source example used; tune per game |
| `Waits.MaxCachedDurations` | 32 | A bound so a loop with random durations cannot fill the cache; extra durations allocate like `new` |
| `yield return null` | does not allocate | The manual says so; `new WaitForSeconds` does |
| `StartCoroutine` | allocates one iterator plus its local variables | A fixed overhead per start; do not start routines per frame |
| `CoroutineSlot` | one extra small iterator per `Restart` | It wraps your routine to know when it ends |
| Component `enabled = false` | does **not** stop a coroutine | Manual: only `activeSelf` false or destroying the script stops it |
| `GameObject.SetActive(false)` | stops every coroutine on that object | Same page. Start the ones you need again in `OnEnable` |
| Exception inside a routine | that routine ends, the error is logged, the caller does not see it | `[verify]` against the manual: it is not documented there |
| `yield` in `try` with `catch` | compile error (CS1626) | A C# rule for iterators; `try/finally` around a `yield` is allowed `[verify]` how Unity treats `finally` when a coroutine is stopped, do not rely on it |
| `WaitForSeconds` | scaled time | Stops while `Time.timeScale` is 0 |
| `WaitForSecondsRealtime` | unscaled time | Create it fresh per wait: whether one instance can be reused is not documented `[verify]` |

## Demo scene

Menu: **Code101 > Demo Scenes > Coroutines**. It generates `Assets/Code101/Coroutines/Demo/CoroutinesDemo.unity`
(plus a `WhiteSquare.png` sprite next to it), opens it and does not touch Build Settings. It needs the whole `Scripts`
folder (Runtime and Editor). Press Play to use it.

**What the scene contains** (all sprites use the built-in `Sprites-Default` material, no lights needed):

| GameObject | Scripts and parts |
|------------|-------------------|
| `Main Camera` | Orthographic camera, size 5, dark background, `AudioListener` |
| `DoorZone` | Trigger `BoxCollider` (3 x 3 x 3) and `SlidingDoor` (Close Delay 0.2, Panel = `DoorPanel`) |
| `DoorZone/DoorPanel` | Grey sprite, the part that slides up by the Open Offset |
| `DoorZone/ZoneMarker` | Faint green sprite showing the trigger area |
| `Player` | Orange sprite, non-trigger `BoxCollider`, kinematic `Rigidbody` (so the trigger reports it) |
| `Flash Scaled Coroutine`, `Flash Scaled Awaitable` | Top row, light blue sprites with `HitFlashCoroutine` / `HitFlashAwaitable`, unscaled time off |
| `Flash Unscaled Coroutine`, `Flash Unscaled Awaitable` | Bottom row, the same components with unscaled time on |
| `DemoController` | `CoroutinesDemoPanel` (the on-screen buttons) and `CoroutinesDemoController` (what the buttons do) |

**In Play mode** use the buttons at the top left of the Game view:

1. **Walk in** and **Walk out** move the `Player` into and out of `DoorZone`. Expected: the panel slides up on enter,
   and slides down after the 0.2 s close delay on exit.
2. **Rapid toggle in/out** moves the `Player` in and out six times, 0.35 s apart. Expected: the panel changes
   direction each time from wherever it is, with no jump, and always one `SlidingDoor` routine running.
3. **Flash both** flashes the sprites of the chosen row. Expected: red for 0.1 s, then the original light blue (not white).
4. **Flash both 5x quickly** calls `Flash` on five consecutive frames. Expected: the sprites stay red while the calls
   keep coming and return to light blue once after the last one; no stuck red, no white.
5. **Flash row** switches between the scaled row and the unscaled row.
6. **Time.timeScale: set to 0** freezes time. Expected: a scaled flash started now stays red (its wait is scaled)
   until you set the scale back to 1, while an unscaled flash still ends after 0.1 s of real time. The door cannot
   react while the scale is 0, because physics does not step. The panel shows the current `Time.timeScale`.

The expected results are read from the code and have not been confirmed in the Editor yet `[verify]`.

## Common mistakes

| Mistake | What happens | Fix |
|---------|--------------|-----|
| `StartCoroutine(Flash())` on every hit | Several flash routines overlap; the last one to finish decides the final colour | Restart through a `CoroutineSlot` |
| `sprite.color = Color.white` at the end | Any real tint is lost | Capture the original colour once in `Awake` and restore that |
| Restoring only at the end of the routine | If the object is deactivated mid-flash, Unity kills the routine and the sprite stays red | Also restore in `OnDisable` |
| `while (true)` with no way out | The routine runs for the rest of the session | Give it an exit condition, stop it from `OnDisable`, or use `RepeatRoutine` with a stop condition |
| `yield return new WaitUntil(() => ...)` for something rare | Polls every frame and allocates a delegate (and a closure if it captures) | Raise an event when the thing happens; use `WaitUntilOrTimeout` only for short waits |
| `new WaitForSeconds(0.1f)` inside a loop | One heap object per iteration | `Waits.Seconds(0.1f)` or a cached field |
| `StopCoroutine(Flash())` | Stops nothing (a new iterator object) | Keep the `Coroutine` handle or the same `IEnumerator`, or use the slot |
| `StopCoroutine(handle)` with a null handle | `NullReferenceException` | `CoroutineSlot.Stop` checks it |
| Using a coroutine for a value you need back | A coroutine cannot return a value | Use a callback (`Action<T>`), an event, or `Awaitable<T>` |
| Starting a routine from a plain class with a hidden runner and forgetting it | It outlives the caller and may touch destroyed objects | Use `Run(owner, routine)` and stop it explicitly |
| Assuming `IsRunning` is true only while running | After a `SetActive(false)` the slot cannot see that Unity stopped the routine | Call `Stop()` in the host's `OnDisable` |
| Awaiting the same `Awaitable` twice | Undefined behaviour (instances are pooled) | Await each returned `Awaitable` once |

## Performance and lifetime

- **Allocation.** Each `StartCoroutine` creates an iterator object whose size is a fixed overhead plus its local
  variables (Unity manual, "Analyzing coroutines"). A cached wait object removes the per-iteration allocation; the
  start cost remains. Lambdas passed to timers allocate when they capture variables. This page claims no speedup: measure
  in a development build with the Profiler, using Deep Profiling to see coroutine code.
- **Where the time shows.** The code before the first `yield` shows under `StartCoroutine`; the rest shows under
  `DelayedCallManager` in the main loop.
- **Cost of many routines.** Thousands of simultaneous coroutines cost CPU; a loop that resumes every frame and never
  really waits is cheaper as an `Update` method.
- **Lifetime.** A coroutine references its host and everything its iterator captured. Stop it when you are done with
  it, and stop it on re-entry (restart) rather than starting a second one.
- **CoroutineRunner.** Its routines belong to the runner, so deleting the caller does not stop them; the owner-checked
  `Run(owner, routine)` notices the destroyed owner only the next time the routine resumes, and it does not follow
  deactivation. The runner is hidden and persistent, so it survives scene loads. Domain reload disabled is handled by
  resetting its static fields at subsystem registration.
- **Awaitable.** `Awaitable` instances are pooled and normally do not allocate (Unity manual, "Introduction to
  asynchronous programming with Awaitable"). Use `destroyCancellationToken` in a MonoBehaviour and cache it before the
  object is destroyed, as the script reference requires.
- **Awaitable and time scale.** The script reference for `WaitForSecondsAsync` does not say whether it follows
  `Time.timeScale` `[verify]`, and there is no real-time variant in 6000.0. `HitFlashAwaitable` therefore measures time
  itself with `Time.time` or `Time.unscaledTime` and waits frame by frame with `NextFrameAsync`.

## Try it

A door that slides open and closes, and restarts when the player walks in and out.

1. Create a **Cube**, name it `DoorPanel`, scale it `(2, 3, 0.3)`. Leave its collider.
2. Create an empty GameObject `DoorZone` in front of it. Add a **Box Collider**, tick **Is Trigger**, size it
   `(4, 3, 3)`. Add **Sliding Door** to `DoorZone` and drag `DoorPanel` into **Panel**.
3. Set **Open Offset** to `(0, 3, 0)`, **Speed** `4`, **Close Delay** `0.5`. Leave **Trigger Layers** on Everything.
4. Make a **Sphere** as the player, add a **Rigidbody** (a trigger needs a moving Rigidbody to report), and drive it with
   a simple script or move it in the Scene view during Play mode.
5. Expected result: stepping into the zone slides the panel up; stepping out waits half a second and slides it down.
   Step out and back in while it is closing: the panel stops closing and goes up from where it is, with no jump back.
   To see that only one routine runs, add a `Debug.Log` as the first line of `MoveRoutine`: you get one message per
   change of direction, and the panel never moves twice as fast.
6. Challenge: make the closing speed a second serialized field. Then rewrite `MoveRoutine` as an `async Awaitable`
   method like `HitFlashAwaitable.FlashAsync` (version counter, `NextFrameAsync`, `destroyCancellationToken`) and
   compare the two.

## With Pretzel

Tested, working Unity code lives in [Uee03/Pretzel](https://github.com/Uee03/Pretzel). Its `core` package
([Packages/com.uee03.pretzel.core](https://github.com/Uee03/Pretzel/tree/main/Packages/com.uee03.pretzel.core)) has timers
and cooldowns, and its `vfx` package ([Packages/com.uee03.pretzel.vfx](https://github.com/Uee03/Pretzel/tree/main/Packages/com.uee03.pretzel.vfx))
has the tested sprite flash and hit stop. The helpers on this page are written for this lesson without them.

## Sources

- Unity manual (6000.0): "Write and run coroutines", "Yield instruction reference", "Analyzing coroutines",
  "Event function execution order" (flowchart read from its SVG labels), "Asynchronous programming with the Awaitable
  class".
- Unity script reference (6000.0): `MonoBehaviour.StartCoroutine`, `MonoBehaviour.StopCoroutine`,
  `MonoBehaviour.destroyCancellationToken`, `Awaitable`, `Awaitable.WaitForSecondsAsync`, `Awaitable.NextFrameAsync`,
  `WaitForSecondsRealtime`.
- Denis Kondratev, [Leveling Up Your Unity Coroutines](https://dzone.com/articles/leveling-up-your-unity-coroutines-advanced-pattern)
  (DZone, 2023): caching waits, nested and chained coroutines, loop exit conditions; its manager example and the
  "infinite loop is a leak" claim are corrected here.
- Brian David, "Create a Hit System in Unity: Collision Detection & Visual Feedback" (Medium, 2024): the hit-flash
  example whose overlapping coroutines and hard-coded restore colour this page fixes.
- Unity e-books "Optimize your game performance for mobile, XR, and the web in Unity" and "Optimize your game
  performance for consoles and PCs in Unity" (Unity 6 editions): garbage collection sources including `new
  WaitForSeconds` and closures.
- C# language reference: iterators and `yield` (the rule about `yield` in a `try` block with a `catch`).
- [Cysharp/UniTask](https://github.com/Cysharp/UniTask): the third-party alternative, not used here.

Nothing was copied from the articles or e-books; the code and text are written for this lesson.

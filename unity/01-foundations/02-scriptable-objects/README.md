# ScriptableObjects done right

Use ScriptableObjects as shared, read-only configuration and as tiny wiring points (event channels, runtime sets,
shared values), and keep everything that changes per object in plain C# classes or MonoBehaviours.

> Status: compiles on Unity 6000.6.12f1 (batch mode) and the plain C# logic passed a 103-check smoke test there; not yet played in the Editor, not yet compiled on 6000.0. Targets Unity 6000.0 and newer. Packages: none (the optional UI Button in **Try it** needs
> Unity UI, which a standard 6000 project already includes).

## What you get

Copy `Scripts/Runtime` and `Scripts/Editor`. Everything is in namespace `Code101.ScriptableObjects`.

| Script | Kind | What it does |
|--------|------|--------------|
| `ItemDefinition` | ScriptableObject | Read-only designer data for one item type: private serialized fields, read-only properties, `OnValidate` clamping. |
| `ItemInstance` | plain C# class | Mutable state of one item (durability, stack). Holds a reference to its definition, never writes to it. |
| `ItemHolder` | MonoBehaviour | Thin adapter: creates an `ItemInstance` from a definition in `Awake`; `Damage(int)` is a UnityEvent target. |
| `RuntimeStateScriptableObject` | abstract SO | Base for SOs with runtime-only state. Resets it in `OnEnable` and when Play mode starts. |
| `GameEventChannel` | SO | Void event channel: `Raise()` and the `Raised` event (`System.Action`). |
| `GameEventChannel<T>` | abstract SO | Same with one payload: `Raise(T)` and `Raised` (`Action<T>`). Lives in `GameEventChannel.Generic.cs`. |
| `Int32EventChannel` | SO | Concrete `GameEventChannel<int>` you can create as an asset. |
| `GameEventListener` | MonoBehaviour | Subscribes in `OnEnable`, unsubscribes in `OnDisable`, invokes a `UnityEvent` shown in the Inspector. |
| `Int32EventListener`, `Int32UnityEvent` | MonoBehaviour, event type | The typed version: forwards the int to a `UnityEvent<int>`. |
| `RuntimeSet<T>` | abstract SO | Shared list with `Add`, `Remove`, `Items` (`IReadOnlyList<T>`), `Count`, `Changed`. |
| `TransformRuntimeSet`, `TransformSetMember` | SO, MonoBehaviour | Concrete set of Transforms and the component that joins and leaves it. |
| `RuntimeVariable<T>`, `Int32Variable` | abstract SO, SO | Shared value: authored `InitialValue`, live `Value`, reset on enable. |
| `Door` | MonoBehaviour | Slides up on `Open()`. Used by **Try it**. |
| `GameEventChannelEditor`, `Int32EventChannelEditor` | Editor (UI Toolkit) | Inspectors with a **Raise** button that only appears in Play mode. |
| `ScriptableObjectsDemoSceneBuilder` | Editor | Menu item **Code101 > Demo Scenes > Scriptable Objects**: builds the demo scene and its assets (see **Demo scene**). |
| `ScriptableObjectsDemoPanel`, `ScriptableObjectsDemoController`, `DemoDoorToggle` | MonoBehaviours | Demo-scene only: IMGUI overlay, the button and status glue, and a toggle adapter for `Door`. Safe to delete with the scene. |

## Why

A MonoBehaviour must live on a GameObject in a scene, and each copy stores its own fields. A ScriptableObject
is an object that lives on its own, usually as an asset file. Several scripts in any scene can point at the same
asset. That gives you three useful things: **one copy of shared data** (the flyweight idea: many objects keep a
reference to one config instead of each carrying duplicate fields), **designer-editable assets** that are not tied to
a scene or prefab (fewer merge conflicts), and **a place to put wiring** between objects that should not know about
each other (events, lists, shared values) without a singleton.

What a ScriptableObject is **not**: a save file. Fields you serialize are stored in the asset. In the Editor, a change
made to the asset while playing stays after you leave Play mode (the Unity e-books describe this; I did not find the
sentence in the 6000.0 manual, so try it once on your machine). In a built game, runtime changes are lost when the
game exits, and the asset on disk is read-only. Treat an SO as read-only configuration. Anything the player changes
needs a real save system (see the Saving data topic) and must be copied *out of* and *into* SOs deliberately.

When **not** to use an SO:

- **Per-instance state.** Ten goblins sharing one `GoblinDefinition` must not share one `currentHealth`. Keep the
  current health in a MonoBehaviour or in a plain class such as `ItemInstance` here.
- **A replacement for every singleton.** An SO "manager" that anyone can read and write is still global mutable
  state, just hidden in an asset. Use SOs for data and for narrow channels, not as a service locator.
- **Logic that needs per-frame callbacks.** A ScriptableObject has no `Update`; it only has the few lifecycle
  messages below. Put the loop in a MonoBehaviour and let it call into the SO.
- **Runtime save data.** See above.

Sources for the ideas: *Create modular game architecture with ScriptableObjects* (Unity 6 and 2020 LTS editions) for
the data container, event channel and runtime set patterns, and *Level up your code with design patterns and SOLID*
and *Level up your code with game programming patterns* for observer and flyweight.

## Install

1. Create or open a Unity 6000.0 (or newer) project.
2. Copy this topic's `Scripts` folder to `Assets/Code101/ScriptableObjects/`. You get two assembly definitions:
   `Code101.ScriptableObjects` (runtime) and `Code101.ScriptableObjects.Editor` (Editor only, references the runtime
   one). The editor scripts use the same C# namespace as the runtime scripts on purpose: a namespace segment called
   `Editor` would hide the `UnityEditor.Editor` class.
3. Wait for the compile to finish. No package is needed.

If your own scripts live in an assembly definition, add `Code101.ScriptableObjects` to its **Assembly Definition
References**. Scripts in the default `Assembly-CSharp` see it automatically (the asmdef has Auto Referenced on).

## Set up

### 1. A definition and its runtime state

1. In the **Project** window choose **Assets > Create > Code101 > Items > Item Definition**. Name it `Sword`.
2. In the Inspector set **Display Name** `Sword`, **Max Stack** `1`, **Max Durability** `100`, **Base Value** `50`,
   **Weight** `3`. Type `0` into **Max Durability**: it snaps to `1` (this is `OnValidate`). Set it back to `100`.
3. Create an empty GameObject, add the `ItemHolder` component, drag `Sword` into **Definition**.

### 2. An event channel and a listener

1. **Assets > Create > Code101 > Events > Game Event Channel**. Name it after what happened or is requested, for
   example `DoorOpenRequested`. Fill the **Description** with who raises it and who listens.
2. On any GameObject add `GameEventListener`. Drag the channel asset into **Channel**. Under **Response** press `+`,
   drag in the object to call, pick a method.
3. For a payload: **Assets > Create > Code101 > Events > Int32 Event Channel** and the `Int32EventListener`
   component. Choose a method with a **Dynamic int** entry (for example `ItemHolder.Damage`) so the raised number is
   passed through.

### 3. A runtime set

1. **Assets > Create > Code101 > Runtime Sets > Transform Runtime Set**, name it `ActiveEnemies`.
2. Add `TransformSetMember` to each enemy prefab and assign `ActiveEnemies`.
3. Any script that needs the enemies holds a field of type `TransformRuntimeSet` and reads `Items`.

### 4. A shared value

1. **Assets > Create > Code101 > Variables > Int32 Variable**, name it `PlayerScore`, set **Initial Value** `0`.
2. Scripts read and write `PlayerScore.Value`. UI can subscribe to `Changed`, or a UnityEvent can call `Add(int)`.

### 5. The Editor inspector

Select a channel asset. In Edit mode you see a hint. In Play mode a **Raise** button appears (for the Int32 channel
also a **Value to raise** field). It calls the same `Raise` your game code calls, so you can test listeners without
writing a test scene.

## Use it

```csharp
using System.Collections.Generic;
using Code101.ScriptableObjects;
using UnityEngine;

public sealed class Chest : MonoBehaviour
{
    [SerializeField] private GameEventChannel _opened;        // sender: knows the channel, not the listeners
    [SerializeField] private Int32Variable _score;
    [SerializeField] private TransformRuntimeSet _enemies;

    public void Open()
    {
        _score.Add(10);
        _opened.Raise();
    }

    public Transform NearestEnemy(Vector3 from)
    {
        Transform best = null;
        float bestSqr = float.PositiveInfinity;
        IReadOnlyList<Transform> items = _enemies.Items;
        for (int i = 0; i < items.Count; i++)
        {
            float sqr = (items[i].position - from).sqrMagnitude;
            if (sqr < bestSqr)
            {
                bestSqr = sqr;
                best = items[i];
            }
        }

        return best;
    }
}
```

A code-only subscriber (no UnityEvent) pairs subscribe and unsubscribe in the same lifecycle pair:

```csharp
private void OnEnable()
{
    _channel.Raised += OnDoorRequested;
}

private void OnDisable()
{
    _channel.Raised -= OnDoorRequested;
}
```

A runtime variable keeps the authored number and the live number apart:

```csharp
int start = _score.InitialValue;   // from the asset, never changed at runtime
_score.Value = start + 5;          // live value, raises Changed
```

## Lifecycle, and the pitfalls that come with it

| Message | When Unity calls it on a ScriptableObject | Use it for |
|---------|--------------------------------------------|------------|
| `Awake` | When the instance is created. | Rarely needed. |
| `OnEnable` | When the object is loaded (also after a script recompile). | Resetting runtime-only fields. |
| `OnDisable` | When it goes out of scope; before `OnDestroy`; before a recompile. | Releasing what `OnEnable` took. |
| `OnDestroy` | When the object is destroyed. | Final cleanup. |
| `OnValidate`, `Reset` | Editor only: asset loaded or value changed; the **Reset** command. | Clamping; default values. |
| `Update` and the rest of the player loop | **Never.** | Put loops in a MonoBehaviour. |

`OnEnable` can run more than once for one asset (load, recompile), so keep it idempotent. The exact order of `OnEnable`
relative to scene objects when the SO is already loaded is not something to depend on; read the asset from a field
and it is loaded before you can use it.

**Null after Destroy.** `Destroy` frees the native object, but the C# object stays until garbage collection, and
Unity makes it compare equal to `null` while still being a real object. The 6000.0 reference for `ScriptableObject`
says the `?.` and `??` operators do not honor that, so write `if (_channel != null)` for Unity objects and keep `?.`
for plain C# delegates such as `Raised?.Invoke()`.

**Dependency direction.** Dependencies point *toward* the asset, never out of it:

```text
Chest (sender) ──> DoorOpenRequested.asset <── GameEventListener ──> Door
Enemy ──> ActiveEnemies.asset <── AI script
ItemInstance ──> ItemDefinition.asset        (the definition knows nothing about instances)
```

An SO must not hold scene objects as serialized fields (assets cannot save references into a scene), and must not
reach into gameplay classes. A runtime set may hold scene objects because its list is runtime-only and marked
`[NonSerialized]`. Senders and listeners depend on the channel type, not on each other.

## Enter Play Mode and Domain Reload

By default Unity reloads the scripting domain when you press Play, which resets static fields and non-serialized
state. You can turn this off for faster iteration: **Edit > Project Settings > Editor**, section **Enter Play Mode
Settings**, dropdown **When entering Play Mode** (choices include **Reload Scene only** and **Do not reload Domain or
Scene**). With Domain Reload disabled the 6000.0 manual says non-serialized fields of MonoBehaviours, ScriptableObjects
and your own types keep the values from the last Play session, statics keep their values, and static events keep
their subscribers. For an SO that means a "runtime" score from yesterday's session is still there today.

The fix used here has two parts:

1. Runtime-only fields are `[NonSerialized]`, so they never reach the asset on disk.
2. `RuntimeStateScriptableObject` resets them in `OnEnable`, **and** a `[RuntimeInitializeOnLoadMethod(
   RuntimeInitializeLoadType.SubsystemRegistration)]` method resets every loaded instance when Play mode starts
   (the manual recommends this attribute for resetting state on entering Play mode, and says it also works in
   ScriptableObjects). Because assets stay loaded when the domain is not reloaded, `OnEnable` alone cannot be trusted.

The reset also clears `Raised` and `Changed`, so a subscriber that was never removed cannot survive into the next
session. Whether Unity itself calls `OnEnable` again on an already-loaded SO when Play mode starts with Domain Reload
disabled is not confirmed in the 6000.0 docs, which is why the explicit hook exists. `FindObjectsOfTypeAll` is
documented as slow; it runs once at startup, never per frame.

> **Correction box**
> - A `UnityAction` field is **not** drawn in the Inspector. Only a serialized `UnityEvent` (or `UnityEvent<T>`
>   subclass) is. A plain `event` or `static event` is never shown either. (One of the e-books lumps them together;
>   that is inaccurate.)
> - A ScriptableObject is **not a save file**. Editor edits stay in the asset, but a build cannot write back to it;
>   runtime values vanish on exit. Persist player data separately.
> - "Variables reset when Play mode ends" is not automatic. You must write the reset (`ResetRuntimeState`).

## Rules and numbers

| Rule | Default here | Why |
|------|--------------|-----|
| Type name carries the role | `...Definition`, `...Channel`, `...Set`, `...Variable` | You can tell what an asset does from its type. Some teams use an `SO` suffix instead; pick one and keep it. |
| Asset name says what it means | `DoorOpenRequested`, `ActiveEnemies`, `PlayerScore` | A designer sees only asset names in the Inspector. |
| Menu path | `Code101/<Category>/<Type>` | `CreateAssetMenu` lists the type under **Assets > Create**; `fileName` is the default name, `order` sorts the menu. |
| Serialized fields | `[SerializeField] private` plus a read-only property | Designers edit, code cannot overwrite the config by accident. |
| Clamping | `OnValidate` | `[Range]` and `[Min]` limit what the Inspector field accepts; `OnValidate` also runs on load and for any change made in the Editor. |
| Subscribe / unsubscribe | `OnEnable` / `OnDisable` | Disabled objects stop receiving events. |
| One concrete class per payload | `Int32EventChannel : GameEventChannel<int>` | Unity creates assets only from concrete, non-generic classes. |
| Runtime-only fields | `[NonSerialized]` plus reset | Keeps stale data out of the asset and out of the next Play session. |
| Set membership | `Add` ignores duplicates, `Remove` ignores strangers | Enabling twice cannot create double entries. |

## Demo scene

Menu: **Code101 > Demo Scenes > Scriptable Objects**. It builds the assets and the scene from code, saves
`Assets/Code101/ScriptableObjects/Demo/ScriptableObjectsDemo.unity` and opens it (nothing is added to Build Settings).
Running the menu again reuses the assets and rebuilds the scene. It needs no Light2D: the sprites use the built-in
`Sprites-Default` material.

Assets in `Assets/Code101/ScriptableObjects/Demo/`: `DoorToggleRequested` (`GameEventChannel`), `PressCounted`
(`Int32EventChannel`), `PressCount` (`Int32Variable`, initial value 0), `DemoMembers` (`TransformRuntimeSet`),
`IronSword` (`ItemDefinition`: Iron Sword, max durability 100).

| GameObject | Components | Role |
|------------|------------|------|
| `Main Camera` | `Camera` (orthographic, size 5), `AudioListener` | Dark background. |
| `Door` | `SpriteRenderer`, `Door` | Brown block; opens by sliding up 3 units. |
| `Door Wiring` | `DemoDoorToggle`, `GameEventListener` | The listener watches `DoorToggleRequested`; its response calls `DemoDoorToggle.Toggle`. |
| `Counter Wiring` | `Int32EventListener` | Watches `PressCounted`; its response calls `Int32Variable.Add` on `PressCount` (dynamic int). |
| `Set Member 1` to `3` | `SpriteRenderer`, `TransformSetMember` | Green circles that join `DemoMembers` while enabled. |
| `Item Holder` | `SpriteRenderer`, `ItemHolder` | Yellow square; creates an `ItemInstance` from `IronSword` in `Awake`. |
| `Demo Panel` | `ScriptableObjectsDemoPanel`, `ScriptableObjectsDemoController` | IMGUI overlay at the top left with four buttons and a status text. |

In Play mode:

1. Press **Toggle door (raise event channel)**. The panel never references the door.
2. Press **Count a press** a few times and read the `Presses` line.
3. Press **Destroy one set member** and watch the `Set members` line and the green circles.
4. Press **Use item (-10 durability)** and compare the two `Item` lines. The Console also logs the `ItemHolder` line.

Expected (derived from the code, confirm in Unity):

- The door slides up 3 units at speed 2 (about 1.5 seconds) on the first press and back down on the second.
- `Presses` rises by 1 per press. `Set members` starts at 3 and drops by 1 per destroy, down to 0, and one green circle disappears each time.
- `Instance Durability` starts at 100 and drops by 10 per press; at 0 the panel adds `(broken)`.
  `Definition asset MaxDurability` stays 100, and the `IronSword` asset in the Project window is unchanged.
- Stop and Play again: presses, set members and durability all start fresh.

## Common mistakes

| Mistake | Fix |
|---------|-----|
| Storing current health or ammo in the SO. | One definition asset for config, a runtime class or MonoBehaviour for current values. |
| Expecting changes to survive in a build. | They do not. Save separately. |
| `public UnityAction OnWin;` and wondering why nothing shows. | Use a `UnityEvent` field. |
| Subscribing in `Start`, unsubscribing never. | Pair `OnEnable` and `OnDisable`. |
| A `static event Action` as a global bus. | Static events keep subscribers alive across Play sessions with Domain Reload off and for the whole app otherwise. Use a channel asset and the reset. |
| Dragging a scene object into an SO field. | The field cannot be saved. Pass the object in at runtime, or use a runtime set. |
| One handler throws and later handlers never run. | Plain delegate invocation stops at the first exception. Keep handlers small and safe. |
| Adding to a set while looping over `Items`. | `Items` is a live view. Copy it first or defer the change. |
| Renaming a serialized field. | The field name is the asset key; renaming loses the stored value. Rename in the same change as the assets. |
| Using `?.` on a possibly destroyed Unity object. | Use `!= null`. |
| Everything in one giant SO "GameManager". | Small assets with one job. |

## Performance and lifetime

- A channel `Raise` is a delegate call: no allocation from the C# call itself. I did not measure `UnityEvent.Invoke`
  cost; a listener that only forwards to a UnityEvent adds that cost per raise.
- Iterate `Items` with a `for` loop. A `foreach` over an `IReadOnlyList<T>` goes through an interface enumerator, which
  allocates.
- `RuntimeSet` replaces `FindObjectsByType` (still available in 6000.0 with a `FindObjectsSortMode`) in code that runs
  often, because the list already exists; it costs one `Add`/`Remove` per enable/disable. No speed-up is claimed
  without a Player-build measurement.
- The flyweight saving is that shared fields exist once per asset instead of once per object. Verify the effect in the
  Memory Profiler for your own data; nothing here was measured.
- Events: unsubscribe in `OnDisable`. A delegate keeps its target alive, so a forgotten subscription keeps a destroyed
  component (and everything it references) from being collected.
- Nothing here is async, so there is no cancellation to manage.

## Try it

Goal: a door opens when a button is pressed, using only an event channel.

1. Copy the scripts (see **Install**).
2. **Assets > Create > Code101 > Events > Game Event Channel**, name it `DoorOpenRequested`.
3. Create a Cube (**GameObject > 3D Object > Cube**), rename it `Door`, scale it to `(2, 3, 0.3)`. Add the `Door`
   component (**Open Offset** `(0, 3, 0)`, **Speed** `2`).
4. On the same object add `GameEventListener`. Assign `DoorOpenRequested` to **Channel**. In **Response** press `+`,
   drag the `Door` object into the slot, choose **Door > Open ()**.
5. Press Play. Click the `DoorOpenRequested` asset in the Project window: the **Raise** button is visible. Click it.
   **Expected:** the door slides up 3 units in about 1.5 seconds. Stop and Play again: the door starts closed, and one
   click still opens it once.
6. Optional UI button: add a uGUI Button to the scene (look in the **GameObject > UI** menu; the exact label differs
   between uGUI versions and I did not confirm it). In its **On Click ()** list press `+`, drag the
   `DoorOpenRequested` asset into the object slot, choose **GameEventChannel > Raise ()**. Press Play and click the
   button. **Expected:** the same door movement. The Button never references the Door.
7. Extra: create an `Int32EventChannel` named `ItemDamaged`, put an `ItemHolder` (with the `Sword`) and an
   `Int32EventListener` on one object, point the listener's response at **ItemHolder > Damage (int)** under
   **Dynamic int**. In Play mode type `30` and press **Raise**. **Expected** Console line:
   `Sword: durability 70/100`. Raise it three more times: `40`, `10`, then `0` followed by `Sword broke.`.
8. Switch **When entering Play mode** to **Do not reload Domain or Scene** and repeat step 5 several times. The door
   still opens once per click and never twice, because the channel's subscribers are cleared and the listener
   unsubscribes in `OnDisable`.

## With Pretzel

[Uee03/Pretzel](https://github.com/Uee03/Pretzel) is the tested source of truth for working Unity code. Its `events` package
([Packages/com.uee03.pretzel.events](https://github.com/Uee03/Pretzel/tree/main/Packages/com.uee03.pretzel.events))
provides a typed event bus and ScriptableObject event channels, and `pooling` is the tested pool. Expect it to use its
own `Pretzel.*` namespaces. The scripts here do not depend on it.

## Sources

- *Create modular game architecture with ScriptableObjects* (Unity 6 edition) and *Create modular game architecture in
  Unity with ScriptableObjects* (2020 LTS edition): data containers, flyweight, event channels, runtime sets, variables.
  Where the editions' code samples are inconsistent, this page follows the 6000.0 docs instead.
- *Level up your code with design patterns and SOLID* (observer, flyweight) and *Level up your code with game
  programming patterns* (observer, subscribing and unsubscribing).
- Unity 6000.0 documentation: [ScriptableObject](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/ScriptableObject.html),
  [CreateAssetMenu](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/CreateAssetMenuAttribute.html),
  [Configuring how Unity enters Play mode](https://docs.unity3d.com/6000.0/Documentation/Manual/configurable-enter-play-mode.html),
  [Enter Play mode with domain reload disabled](https://docs.unity.com/en-us/engine/6000.0/manual/programming-environment/code-reload-serialization/code-reloading-editor/domain-reloading),
  [Editor.CreateInspectorGUI](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/Editor.CreateInspectorGUI.html),
  [InspectorElement.FillDefaultInspector](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/UIElements.InspectorElement.FillDefaultInspector.html),
  [UnityEvent&lt;T0&gt;](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/Events.UnityEvent_1.html),
  [Resources.FindObjectsOfTypeAll](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/Resources.FindObjectsOfTypeAll.html).
- See also `unity/SOURCES.md` in this repository.

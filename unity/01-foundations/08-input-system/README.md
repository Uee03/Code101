# The new Input System: actions, buffering, contexts and rebinding

Level: intermediate. This page shows how the Input System package turns raw keys, sticks and buttons into named
actions, and ships a small set of scripts on top of it: actions built in code, an `InputReader` that re-broadcasts them,
a forgiving-input buffer, a context stack, input blockers and a rebinding service that saves to disk.

> Status: compiles on Unity 6000.6.12f1 (batch mode) and the plain C# logic passed a 103-check smoke test there; not yet played in the Editor, not yet compiled on 6000.0. Targets Unity 6000.0 and newer. Packages: `com.unity.inputsystem` (Input System), 1.11 or
> newer.

**Version floor.** Every API used here was checked against the Input System **1.11** documentation, the line that
Unity 6000.0 lists for the package `[verify the exact version your 6000.0 editor installs in Package Manager]`. The
maintainer's test project has 1.20.1; the one behaviour that was read from that source (binding ids, see
[Common mistakes](#common-mistakes)) is called out where it matters.

## What you get

| Script | What it does |
|--------|--------------|
| `GameInputActions` | Plain C# class that builds the `Gameplay` map (Move, Jump, Dash, Interact, Look) and the `UI` map (Navigate, Submit, Cancel) in code. `IDisposable`; `Enable(map)`, `Disable(map)`, `EnableOnly(map)`, `DisableAll()`, `UseBindingGroup(group)`. No asset needed. |
| `InputReader` | MonoBehaviour adapter. C# events `Moved`, `JumpPressed`, `JumpReleased`, `DashPressed`, `InteractPressed`; polled `MoveValue`, `LookValue`, `JumpHeld`. Subscribes in `OnEnable`, unsubscribes in `OnDisable`, disposes in `OnDestroy`. |
| `InputBuffer` | Plain C# "forgiving input": `Press(now)`, `Peek(now)`, `Consume(now)`, `Clear()`, `WindowSeconds` (default 0.12). Used for jump buffering. |
| `InputContextStack` | Stack of named contexts (`Gameplay`, `Menu`, `Dialogue`): `Push`, `Pop`, `Current`. The reader enables exactly one action map for the top context. |
| `InputBlockers` | Named reasons that block gameplay input (`"SceneLoad"`, `"Cutscene"`): `Block`, `Unblock`, `IsBlocked`. |
| `RebindService` | Interactive rebind (`PerformInteractiveRebinding`), display strings, reset to default, save and load of overrides. |
| `BindingOverrideStore` | Plain `System.IO` JSON file in `persistentDataPath` for binding overrides. No other package or topic needed. |
| `InputDemo` | The Try-it example: moves a transform, jumps with a buffered press, rebinds Jump on a key press. Also exposes `JumpBuffer` and a `Jumped` event (seconds the press was buffered, 0 if not) for the demo scene. |
| `InputsDemoPanel`, `InputsDemoVisuals` | Demo scene helpers: an IMGUI overlay (readouts and buttons) and the top-down visuals (hop, dash flash, interact indicator). |
| `Editor/InputsDemoSceneBuilder` | Menu item **Code101 > Demo Scenes > Input System** that builds the demo scene by code (see [Demo scene](#demo-scene)). |
| `Code101.Inputs.asmdef` | Assembly `Code101.Inputs`, references `Unity.InputSystem`. |
| `Editor/Code101.Inputs.Editor.asmdef` | Editor-only assembly for the scene builder. |

## Why

Reading `Keyboard.current.spaceKey.wasPressedThisFrame` works until you want a gamepad, a rebindable key, a menu that
must not jump, or a second player. The Input System separates the **purpose** of an input (an *action* called "Jump")
from the **controls** that trigger it (Space, gamepad south button). Game code talks to actions; bindings decide which
device controls feed them. That is why one `Jump` handler covers keyboard, gamepad and, later, touch.

There are three ways to use it, and they combine:

| Way | You write | Good for | Cost |
|-----|-----------|----------|------|
| **`PlayerInput` component** | An `.inputactions` asset, a `PlayerInput` on a GameObject, methods named after actions (`OnMove`) | Prototypes, local multiplayer (it handles joining and device pairing) | Behaviour choice (Send Messages, Broadcast Messages, Invoke Unity Events, Invoke C# Events) is wired by name or in the Inspector, so a rename breaks it silently |
| **Generated C# class** | An `.inputactions` asset with **Generate C# Class** ticked | Type-safe access (`controls.Gameplay.Move`) and a callback interface per map | An asset plus a generated file to keep in version control |
| **Actions built in code** (this page) | A plain class that creates `InputActionMap` and `InputAction` objects | A library or lesson with no assets to ship, reviewable diffs, copy-paste | No visual editor; you must `Dispose` what you create |

This topic builds the actions **in code** for three reasons: there is no asset file to ship or lose in a merge, a
binding change is a one-line diff a reviewer can read, and a learner can copy the folder into any project. The asset
workflow is the better fit for designers who tune bindings, and Unity 6 projects from the template already have one:
a project-wide actions asset named **InputSystem_Actions** (Project Settings > Input System Package). Read it with
`InputSystem.actions.FindAction("Move")`; actions in the project-wide asset are enabled by default. Actions you build
in code are **disabled until you enable them**. The two coexist: nothing here touches the project-wide asset.

The scripts keep the usual split: rules in plain C# classes that take time and input as parameters (`InputBuffer`,
`InputContextStack`, `InputBlockers`), and one thin MonoBehaviour (`InputReader`) that connects them to Unity.

## Install

1. Open **Window > Package Manager**, switch to **Unity Registry**, select **Input System**, click **Install**
   (a Unity 6 template project already has it).
2. When Unity asks whether to enable the new input backends, click **Yes**; the Editor restarts. If it does not ask,
   or you declined: **Edit > Project Settings > Player > Other Settings > Active Input Handling** and choose
   **Input System Package (New)** (the other choices are **Input Manager (Old)** and **Both**). Changing it requires
   an Editor restart. With the new system only, `UnityEngine.Input.GetKey` and friends stop working.
3. Copy this topic's `Scripts` folder to `Assets/Code101/Inputs/`. The asmdef `Code101.Inputs` references
   `Unity.InputSystem`; without the package the folder does not compile.

## Set up

1. In **Project Settings > Input System Package** click **Create settings asset** if you want to edit settings. The
   one that matters here is **Update Mode** (see [Rules and numbers](#rules-and-numbers)): leave it on
   **Process Events In Dynamic Update**.
2. Create an empty GameObject named `Input` and add the **Input Reader** component. Fields: **Overrides File Name**
   (`input-bindings.json`) and **Load Saved Bindings** (on).
3. For the Try-it, create a Cube, add **Input Demo** and drag the `Input` object into its **Reader** field.
4. If the scene has UI (uGUI) and only the new system is active, select the **EventSystem** object and make sure it has
   **Input System UI Input Module** (remove the old **Standalone Input Module**). The manual says uGUI must always use
   this module. UI Toolkit in 2023.2 and newer maps the project-wide `UI` actions itself and does not need it.

The code-built `UI` map in `GameInputActions` is for **your own** menu logic. It is not what uGUI uses: the UI input
module reads its own actions asset (by default the package's `DefaultInputActions`).

## Use it

### Concepts in one place

| Term | Meaning |
|------|---------|
| **Action map** | A named group of actions (`Gameplay`, `UI`). Enable or disable the whole map at once. |
| **Action** | A named intent. Its **type** decides when callbacks fire: **Value** (continuous: starts when the input leaves its default, performs on every change, cancels when it returns to default), **Button** (performs on press, cancels on release), **PassThrough** (performs on every change, no disambiguation, no started or canceled unless an interaction adds them). |
| **Control type** | What the action expects: `Vector2`, `Button`, `Axis`. Set it with `expectedControlLayout` so rebinding only offers fitting controls. |
| **Binding** | The link from an action to a control path such as `<Keyboard>/space` or `<Gamepad>/buttonSouth`. |
| **Composite** | Several controls acting as one: `2DVector` (parts `up`, `down`, `left`, `right`; default mode normalizes so diagonals are not faster) or `1DAxis` (parts `positive`, `negative`). A `Vector2` action cannot bind a single key directly; a composite makes the four keys a vector. |
| **Interaction** | Decides *when* a binding performs: `Press`, `Hold`, `Tap`, `SlowTap`, `MultiTap`; for example `"hold(duration=0.75)"`. |
| **Processor** | Changes the value: `Invert`, `InvertVector2`, `Normalize`, `NormalizeVector2`, `Scale`, `ScaleVector2`, `Clamp`, `AxisDeadzone`, `StickDeadzone`. |
| **Phases** | `started`, `performed`, `canceled` (plus waiting and disabled). A press-and-release button goes performed then canceled. |
| **Binding group / control scheme** | A tag on bindings (`"Keyboard&Mouse"`, `"Gamepad"`). A `PlayerInput` pairs devices to a scheme; in code set `map.bindingMask = InputBinding.MaskByGroup(group)`. |

Building actions in code looks like this (this is what `GameInputActions` does for Move):

```csharp
InputActionMap map = new InputActionMap("Gameplay");
InputAction move = map.AddAction("Move", InputActionType.Value, expectedControlLayout: "Vector2");
move.AddCompositeBinding("2DVector")
    .With("Up", "<Keyboard>/w", "Keyboard&Mouse")
    .With("Down", "<Keyboard>/s", "Keyboard&Mouse")
    .With("Left", "<Keyboard>/a", "Keyboard&Mouse")
    .With("Right", "<Keyboard>/d", "Keyboard&Mouse");
move.AddBinding("<Gamepad>/leftStick", groups: "Gamepad");
map.Enable();
```

### Subscribe to the reader

```csharp
public class PlayerJump : MonoBehaviour
{
    [SerializeField] private InputReader _reader;

    private void OnEnable()
    {
        _reader.JumpPressed += OnJumpPressed;
        _reader.JumpReleased += OnJumpReleased;
    }

    private void OnDisable()
    {
        _reader.JumpPressed -= OnJumpPressed;
        _reader.JumpReleased -= OnJumpReleased;
    }

    private void OnJumpPressed() { /* press the buffer, see below */ }
    private void OnJumpReleased() { /* cut the jump short */ }
}
```

Named methods, not lambdas: a lambda cannot be unsubscribed.

### Callbacks or polling

| Use | For | Why |
|-----|-----|-----|
| **Events** (`performed`, `canceled`) | One-shot things: jump, dash, interact, open menu | You react once per press, even if the frame rate drops |
| **Polling** (`ReadValue<T>()`, `IsPressed()`) | Continuous values: move, look, "is jump still held" | You sample the value exactly when you need it |
| **`WasPressedThisFrame()` / `WasReleasedThisFrame()`** | A press check inside `Update` | True for the whole frame in which it happened; "frame" means the current dynamic update (or fixed update, see Update Mode) |

`InputReader.MoveValue` returns zero while the Gameplay map is disabled or input is blocked; `IsPressed()` on a disabled
action is false (documented).

### Which update loop

By default the Input System processes events once, right before each `Update` (**Process Events In Dynamic Update**).
Physics runs in `FixedUpdate`, which can run zero, one or several times per rendered frame. So a press that happens on
a frame where `FixedUpdate` does not run is missed by `WasPressedThisFrame()` there, and one that happens on a frame
where it runs twice is seen twice. The fix is to **sample in `Update` and apply in `FixedUpdate`**:

```csharp
private Vector2 _move;

private void Update()
{
    _move = _reader.MoveValue;
}

private void FixedUpdate()
{
    _body.linearVelocity = new Vector2(_move.x * _speed, _body.linearVelocity.y);
}
```

Use events or the buffer to latch one-shot presses in `Update` and consume them in `FixedUpdate`. The package
documentation also says that in Dynamic Update mode, querying input state in `FixedUpdate` logs errors in the Editor and
in development builds, and that release builds return the dynamic-update value `[verify whether that applies to
action reads or only to direct device reads]`. Either way, do not read input in `FixedUpdate`. The alternative setting,
**Process Events In Fixed Update**, moves processing in front of each `FixedUpdate`; it is a project-wide choice and
changes what "this frame" means for every `WasPressedThisFrame()`, so leave it alone unless the whole game is physics.

### Jump buffering with `InputBuffer`

A player presses jump a few frames **before** landing. Without help the press is lost and the game feels unresponsive.
`InputBuffer` remembers the press for a short window:

```csharp
private readonly InputBuffer _jumpBuffer = new();

private void OnJumpPressed()
{
    _jumpBuffer.Press(Time.time);
}

private void Update()
{
    if (_isGrounded && _jumpBuffer.Consume(Time.time))
    {
        StartJump();
    }
}
```

`Peek(now)` answers "is a press still fresh" without using it up; `Consume(now)` answers and uses it up so one press
causes one jump; `Clear()` forgets it (respawn, scene change). Time is a parameter, so you can unit-test the class with
fake times. The window is a feel value, not a law: 0.12 s is about seven frames at 60 fps, long enough to cover an
early press and short enough that a jump the player no longer wants does not fire. Another platformer write-up uses
0.2 s; tune between roughly 0.08 and 0.2 s in play tests.

### Contexts and blockers

```csharp
_reader.Contexts.Push(InputContextStack.MenuContext);   // pause: UI map on, Gameplay off
_reader.Contexts.Pop();                                  // back to Gameplay

_reader.Blockers.Block("SceneLoad");                     // gameplay events stop, MoveValue is zero
_reader.Blockers.Unblock("SceneLoad");
```

- **Context stack.** `Gameplay` is the base. `Push("Menu")`, then `Push("Dialogue")`: `Current` is `Dialogue`; `Pop()`
  returns to `Menu`, then `Gameplay`. **Popping the base does nothing and returns false**, so there is always one
  context. Pushing the context that is already on top does nothing and returns false. `Changed(previous, current)`
  fires on each change. `InputReader` maps `Gameplay` to the `Gameplay` map and every other context to the `UI` map, so
  exactly one map is enabled. Disabling a map cancels actions that are in progress (documented for `Disable()`), so
  `Moved(zero)` and `JumpReleased` fire and nothing stays stuck; the reader also raises them itself if needed.
- **Blockers.** A reason counts once (`Block("Cutscene")` twice, `Unblock` once: unblocked). `IsBlocked` is true while
  any reason is active. Named reasons mean a cutscene ending cannot accidentally unblock a scene load. Blocking and
  unblocking raise `Moved` so listeners stop or resume.

Blockers are for "gameplay input is off but the map stays on"; contexts are for "a different set of controls is on".

### Control schemes and devices

`<Gamepad>/buttonSouth` means the bottom action button on **any** gamepad (A on Xbox, Cross on PlayStation); East, West,
North are the others. A binding path can name a device layout (`<Keyboard>`, `<Mouse>`, `<Gamepad>`) or a control
usage. `Keyboard.current` and `Gamepad.current` are null when no such device is present, so check before use. To limit
the actions to one device family:

```csharp
_reader.Actions.UseBindingGroup(GameInputActions.GamepadGroup);
_reader.Actions.UseAllBindingGroups();
```

Gamepad support needs no extra code: the bindings are already on the actions. Mouse delta (Look) is a per-frame pixel
movement while the right stick is a rate, so a real game scales them differently, for example with a `ScaleVector2`
processor on one binding.

### Rebinding

```csharp
InputAction jump = _reader.Actions.Jump;
int index = jump.GetBindingIndex(GameInputActions.KeyboardMouseGroup);
_reader.Rebinding.StartRebind(jump, index, "<Keyboard>");
```

`RebindService.StartRebind` does the following, each step for a reason:

1. It **disables the action**; an action must not be enabled while it is rebound. It remembers whether it was enabled
   and re-enables it afterwards (only if its map is still enabled).
2. It calls `PerformInteractiveRebinding(bindingIndex)` and excludes `<Pointer>/position` and `<Pointer>/delta` so
   mouse movement does not become the binding.
3. `WithCancelingThrough("<Keyboard>/escape")` makes Escape cancel the rebind.
4. `OnMatchWaitForAnother(0.1f)` waits a moment for a better match, as in the package's own Rebinding UI sample.
5. `OnComplete` and `OnCancel` **dispose the operation** (the manual says unmanaged memory leaks otherwise), restore the
   action and raise `RebindCompleted` or `RebindCanceled`. Completion also saves the overrides.

`GetDisplayString(action, bindingIndex)` or `GetDisplayString(action, group)` return text for a button label (for
example "Space"). `ResetToDefault(action)` removes the overrides of one action; `ResetAllToDefault()` removes all and
deletes the file. A composite binding cannot be rebound as a whole: pass the index of one **part** (for Move, the
index of `Up`, `Down`, ...), not the header.

**Saving.** `SaveBindingOverridesAsJson()` and `LoadBindingOverridesFromJson(json)` exist as extension methods on
`IInputActionCollection2`, which `InputActionMap` and `InputActionAsset` implement, so they compile for maps built in
code. They find each binding by its **id**, and a binding added in code gets a **new random id each run** (read from the
1.20.1 package source `[verify the same on 1.11]`), so a file saved last session would match nothing. `BindingOverrideStore`
therefore stores `map`, `action`, `binding index` and `override path`; indices are stable because the code always
builds the same bindings in the same order. If you change the binding list in code, old saves may point at different
bindings: delete the file or add a version field.

### The asset workflow, with the template's `InputSystem_Actions`

If you prefer an asset: select the `.inputactions` asset, tick **Generate C# Class** in the importer Inspector and click
**Apply**. Unity writes a wrapper class named after the asset with one property per map, plus an interface per map with
one `On<Action>(InputAction.CallbackContext)` method per action (nested in the wrapper in newer packages `[verify the
exact interface name in your generated file]`):

```csharp
// For an asset "MyControls" with a map "Gameplay" and actions "Move" and "Jump".
public class PlayerScript : MonoBehaviour, MyControls.IGameplayActions
{
    private MyControls _controls;

    private void OnEnable()
    {
        _controls ??= new MyControls();
        _controls.Gameplay.SetCallbacks(this);
        _controls.Gameplay.Enable();
    }

    private void OnDisable()
    {
        _controls.Gameplay.Disable();
    }

    private void OnDestroy()
    {
        _controls.Dispose();
    }

    public void OnMove(InputAction.CallbackContext context) { /* read context.ReadValue<Vector2>() */ }
    public void OnJump(InputAction.CallbackContext context) { /* react to context.phase */ }
}
```

Open `InputSystem_Actions` to see how a designer would set up the same thing: the template asset has a `UI` map
(required by UI Toolkit: map name, action names and types must stay as they are) and a gameplay map, which I believe is
named `Player` `[verify in your project]`. `InputReader` could implement that generated interface and drop all the
subscription code; building actions in code trades that for having no asset.

## Rules and numbers

| Setting | Default | Why |
|---------|---------|-----|
| Active Input Handling | **Input System Package (New)** | One input system. **Both** is for migrating old scripts; it keeps two systems alive. |
| Update Mode | Process Events In Dynamic Update (the package default) | Input is processed before `Update`. Sample there, apply in `FixedUpdate`. |
| `InputBuffer.WindowSeconds` | 0.12 s | About seven frames at 60 fps; a tuning value, not measured here. |
| Rebind cancel control | Escape | The usual "back out" key. |
| `OnMatchWaitForAnother` | 0.1 s | Short pause so a modifier plus key can win over the first control. |
| Base context | `Gameplay` | Cannot be popped; there is always exactly one active context. |
| Blocker reasons | Compared with `StringComparison.Ordinal`, each counts once | A reason is an id, not text a person types. |
| Overrides file | `persistentDataPath/input-bindings.json` | Unity's per-user writable folder; written through a `.tmp` file and then moved into place. |
| `2DVector` mode | Digital normalized (package default) | Diagonal keyboard input has length 1, not 1.41. |

## Demo scene

Menu: **Code101 > Demo Scenes > Input System**. It builds `Assets/Code101/Inputs/Demo/InputsDemo.unity` (plus a
generated `Square.png` sprite next to it), saves it, selects it and opens it. Nothing is added to Build Settings.
**Active Input Handling must be Input System Package (New) or Both**, otherwise `Keyboard.current` is unavailable and
the builder logs a warning; the panel also says so.

| GameObject | Scripts / components | Purpose |
|------------|----------------------|---------|
| `Main Camera` | `Camera` (orthographic, size 5, looks straight down from y 10), `AudioListener` | Top-down view; W moves the square up the screen. |
| `Floor` | `SpriteRenderer` | Dark 16 x 8 arena. |
| `Input` | `InputReader` | The reader with default fields. |
| `Player` | `InputDemo`, `InputsDemoVisuals` | `InputDemo` moves and jumps it; the visuals keep it inside the arena and lift and enlarge `Body` while it is in the air. |
| `Player/Shadow`, `Body`, `Dash Ring`, `Interact Indicator` | `SpriteRenderer` each | Shadow, the square, an orange ring that flashes on dash, a small indicator at its top right that lights on interact. |
| `Demo Panel` | `InputsDemoPanel` | IMGUI overlay: instructions, readouts, buttons. |

In Play mode:

1. Move with WASD, arrows or a gamepad stick. Press **Space** to hop (the square lifts and grows). Tap Space a moment
   before it lands: the jump fires on landing and the panel's `buffered` counter goes up, with `last wait` showing how
   early you pressed (the window is the `Buffer window` value, 0.120 s by default).
2. Press **Left Shift**: the ring flashes. Press **E**: the indicator lights for about half a second.
3. Click **Push Menu context** (or press **Tab**): the stack readout shows `Gameplay > Menu`, the enabled map becomes
   `UI`, and the square turns grey and ignores movement. **Pop context** (or Tab again) returns to `Gameplay`.
4. Click **Block input: scene load**: `Blocked by` shows `SceneLoad`, the square turns grey and ignores input; click
   again to unblock.
5. Click **Rebind Jump**, then press a keyboard key (for example **J**): the prompt shows while waiting, then
   `Jump binding (keyboard)` shows the new key, `Last event` says the rebind was saved, and Space no longer jumps.
   **Escape** cancels. **Reset binding** restores Space and saves.
6. With J bound, click **Clear in memory**: the readout returns to Space but the saved file is untouched. Click
   **Load overrides**: it shows J again (`Last event` shows how many overrides were applied). **Save overrides**
   writes the current state to `persistentDataPath/input-bindings.json`.

The readouts refresh on every event and four times a second, so the T hotkey of `InputDemo` (reset Jump) is picked up
too. The buttons are disabled while a rebind waits for a key. `[verify]` The maintainer confirms this flow in the
Editor; it was derived from the code and not played.

## Common mistakes

| Mistake | What happens | Fix |
|---------|--------------|-----|
| Forgetting `Enable()` on actions built in code | Callbacks never fire, `ReadValue` stays zero | Enable the map (`EnableOnly`, or the reader's `OnEnable`). Only the project-wide asset starts enabled. |
| Not disposing actions built in code | The internal state (GC heap and unmanaged memory) is held until disposed | `GameInputActions.Dispose()` in `OnDestroy`; `RebindService.Dispose()` for a running rebind. |
| Reading input in `FixedUpdate` | Presses are missed or seen twice because `WasPressedThisFrame()` is tied to the update, and errors may be logged | Sample in `Update`, apply in `FixedUpdate`. |
| Subscribing twice | The handler runs twice per press | Subscribe in `OnEnable`, unsubscribe in `OnDisable`, with named methods. Never subscribe in `Update`. |
| Domain reload disabled (Project Settings > Editor > Enter Play Mode Settings) leaves static subscriptions | Handlers from the previous Play session still run | Instance subscriptions die with the instance. For static events (yours, or `InputSystem.onDeviceChange` or `onActionChange`) reset them in a method marked `[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]`. |
| EventSystem still has **Standalone Input Module** with only the new system active | uGUI gets no input and the old module reads the old Input class `[verify: the manual says uGUI needs the UI Input Module; the exact error text is not in the 1.11 manual]` | Use **Input System UI Input Module**. |
| Rebinding while the action is enabled | Unity refuses to rebind an enabled action `[verify the exact exception]`; the manual says some configuration, such as bindings, cannot change while an action is enabled | `RebindService` disables the action first. |
| Letting mouse movement or Escape become the binding | Jump bound to "Mouse delta" | The exclusions and the cancel control in `RebindService`. |
| Saving overrides with `SaveBindingOverridesAsJson` for code-built maps | The file loads, but nothing is restored next session | `BindingOverrideStore` (index based). |
| Calling `Application.persistentDataPath` from a MonoBehaviour field initializer or constructor | Unity does not allow it there | Create the store lazily; `InputReader` does it in `EnsureCreated`. |
| Renaming the `UI` map or its actions in the project-wide asset | UI Toolkit stops receiving input; it expects that map name, action names and types | Edit bindings only; do not rename. |

## Performance and lifetime

- **Lifetime.** `GameInputActions` owns two `InputActionMap`s; call `Dispose` once (the class makes a second call safe).
  `InputReader` disposes in `OnDestroy`. A rebind operation is disposed when it completes, cancels, or when
  `RebindService.Dispose()` runs.
- **Subscriptions.** `InputReader` unsubscribes everything in `OnDisable` and disables all maps, so a disabled reader
  receives nothing.
- **Allocation.** The scripts do not use LINQ and keep no per-frame string formatting; `Debug.Log` with interpolation
  happens only on a jump in `InputDemo`. I did **not** measure allocations in a player build, so there is no
  zero-allocation claim here. `InputBuffer` is two floats and no allocation by construction.
- **No per-frame lookups.** `InputReader` holds typed `InputAction` references; it never calls `FindAction`,
  `GetComponent` or `Find*` per frame.

## Try it

1. Make a new scene with a Cube at the origin, an empty `Input` object with **Input Reader**, and **Input Demo** on the
   Cube (assign the Reader).
2. Press Play. **WASD**, the arrow keys or a gamepad left stick move the cube on the XZ plane. Space or gamepad south
   makes it jump. Tap Space just before it lands: the Console prints `Buffered jump: pressed 0.0xxs before landing.` and
   it jumps the moment it touches down. Press it earlier than 0.12 s before landing and nothing buffers.
3. Hold Space and release early: the jump is cut short (`Jump Cut`).
4. Press **R**. The Console prints `Press a key for Jump (Escape cancels).` Press **J**: `Jump is now: J`; Space no longer
   jumps, J does. Stop Play, press Play again: J is still the jump key, because the override was saved to
   `persistentDataPath/input-bindings.json`.
5. Press **R** then **Escape**: `Rebind of Jump canceled.` and the old key still works. Press **T**: the Jump binding
   is reset to Space.
6. Press **Tab**: the context becomes `Menu`; the UI map is enabled and WASD no longer moves the cube. Press **Tab**
   again to return.

If nothing moves, check the Console for the `InputDemo needs an InputReader reference` error and **Active Input
Handling** (Install, step 2). The R, T and Tab hotkeys read the keyboard device directly so they do not appear in the
rebindable action set.

## With Pretzel

Tested, working Unity code lives in [Uee03/Pretzel](https://github.com/Uee03/Pretzel). Its `input` package
([Packages/com.uee03.pretzel.input](https://github.com/Uee03/Pretzel/tree/main/Packages/com.uee03.pretzel.input)) has an
`InputBuffer` with the same shape (`Press`, `Peek`, `Consume`, `Clear`, a 0.12 s default window, time passed as `now`),
plus an input context stack, input blockers for named reasons, device tracking, and a safe rebind with saved overrides.
This page's scripts are written for the lesson, not copied; where they differ, prefer the Pretzel version, which is the
tested one.

## Sources

- Input System package manual and scripting API, version 1.11: "Installation guide", "Actions", "Input Bindings"
  (composites, rebinding, saving and loading rebinds, display strings, control schemes), "Input settings" (Update Mode),
  "Project-wide Actions", "Input Action Assets", "Player Input component", "UI support"; API pages for `InputAction`
  (`WasPressedThisFrame`, `IsPressed`, `WasReleasedThisFrame`, `Dispose`), `InputActionMap`, `InputActionType`,
  `InputSettings.UpdateMode`, `InputActionRebindingExtensions` and its `RebindingOperation`, `InputActionSetupExtensions`.
- Unity manual (6000.0): Windows Player settings, "Active Input Handling".
- Unity e-book "Create modular game architecture in Unity with ScriptableObjects" (Unity 6 edition): the idea of an
  `InputReader` that wraps actions and re-broadcasts them as events, and the remark that it can be overkill for tiny
  games. Unity e-book "Level up your code with game programming patterns": the command pattern as the origin of
  "input becomes an object". Neither is copied.
- Article "How to make 2D platformer movement that feels good": the jump-buffer idea and its 0.2 s value.
- Input System 1.20.1 package source in the maintainer's test project: read only to check how binding ids are
  generated and matched; nothing was copied.

Nothing was copied from the e-books or articles; the code and text are written for this lesson.

# Tweening without a library

Move, scale, fade and follow with plain C#: easing functions, frame-rate independent smoothing, and a small
`Awaitable` runner that cancels cleanly. Level: intermediate.

> Status: compiles on Unity 6000.6.12f1 (batch mode) and the plain C# logic passed a 103-check smoke test there; not yet played in the Editor, not yet compiled on 6000.0. Targets Unity 6000.0 and newer. Packages: none.

## What you get

Everything lives in `Scripts/Runtime` (assembly and namespace `Code101.Tweening`). Copy the folder and it compiles on
its own.

| Script | What it does |
|--------|--------------|
| `Ease.cs` | Enum naming every easing curve (33 names: Linear, the in/out/in-out families, Smoothstep, Smootherstep). |
| `Easing.cs` | Pure `float -> float` easing functions and `Easing.Evaluate(Ease, t)` (a `switch`, no delegates). |
| `Smoothing.cs` | `ExpDecay` for `float`, `Vector2`, `Vector3`, `Color`: frame-rate independent "chase the target". |
| `SpringDamper.cs` | Critically damped spring on one float (`Value`, `Velocity`, `Update`): an alternative to `SmoothDamp`. |
| `FloatTween.cs` | Fixed-length tween core with no Unity types: `Advance(dt)` returns the eased value, `IsDone`. |
| `TweenRunner.cs` | `TweenAsync(...)`: plays a `FloatTween` with `Awaitable.NextFrameAsync`. |
| `TweenExtensions.cs` | `MoveToAsync`, `ScaleToAsync` (`Transform`), `FadeToAsync` (`CanvasGroup`), `ColorToAsync` (`SpriteRenderer`). |
| `TweenCoroutines.cs` | The same idea as a coroutine: `MoveTo` as an `IEnumerator`. |
| `TweenSlot.cs` | "One tween at a time" holder: a new run cancels the old one and disposes its token source. |
| `TweenDemo.cs` | Demo component with no Editor code: popping object, fading panel, two followers. |
| `TweenEaseRow.cs`, `TweenDemoPanel.cs`, `TweenDemoControls.cs` | Helpers for the demo scene (see **Demo scene**). |
| `Scripts/Editor/TweeningDemoSceneBuilder.cs` | Menu item that builds the demo scene by code (Editor assembly `Code101.Tweening.Editor`). |
| `Code101.Tweening.asmdef` | Assembly definition (no references, auto-referenced). |

## Why

The tutorial pattern `value = Mathf.Lerp(value, target, Time.deltaTime)` looks like a tween and is not one. It feeds
the *current* value back in as the start every frame, so each frame closes a fraction of the remaining gap. That has
three consequences: it eases out whether you wanted that or not, it never arrives (the gap only shrinks, it never
reaches zero), and the result depends on the frame rate when the factor is a constant (see the maths below). The
article this page is checked against, *The right way to Lerp in Unity (with examples)* by John French on Game Dev
Beginner, makes the same point and shows the fix for fixed-length tweens; see Sources.

There are five honest ways to move a value over time, and each answers a different question:

| You want | Use | Why |
|----------|-----|-----|
| A fixed duration, with a feel (pop, fade, slide) | Normalized time `t = elapsed / duration`, reshaped by an easing function, snapped to the end | Predictable length, shape you choose, exact end value. |
| "Keep chasing that value", any frame rate | Exponential smoothing `1 - exp(-rate * dt)` | One number to tune, never explodes, safe for a moving target. |
| A constant speed | `Mathf.MoveTowards` / `Vector3.MoveTowards` | Arrives exactly, never overshoots. |
| A smooth follow with momentum (camera, UI cursor) | `Mathf.SmoothDamp` / `Vector3.SmoothDamp`, or `SpringDamper` | Critically damped: no wobble, velocity carries across frames. |
| A shape a designer can edit | `AnimationCurve` | Drag points in the Inspector instead of changing code. |

### The maths of the exponential factor (my own derivation, not from the article)

The article only recommends `SmoothDamp` for following. The frame-rate independent factor below is my own
derivation; check it before you trust it.

Model "close a fixed share of the gap per second" as the equation `dx/dt = -k * (x - T)`, where `T` is the target and
`k > 0` is a rate in 1/seconds. Let `g = x - T` be the gap. Then `dg/dt = -k * g`, whose solution is
`g(t) = g0 * e^(-k * t)`. Over one frame of length `dt` the gap is multiplied by `e^(-k * dt)`:

```text
x1 = T + (x0 - T) * e^(-k*dt)
   = x0 + (T - x0) * (1 - e^(-k*dt))
   = Lerp(x0, T, 1 - e^(-k*dt))
```

So the lerp factor is `f = 1 - e^(-k * dt)`. Frame-rate independence follows from the exponent: two frames of `dt / 2`
multiply the gap by `e^(-k*dt/2) * e^(-k*dt/2) = e^(-k*dt)`, the same as one frame of `dt`. Useful readings:

- The gap falls to `1/e` (about 37 percent left, 63 percent closed) after `1 / k` seconds, and to about 5 percent left
  (`1 - e^-3 = 0.950`) after `3 / k` seconds.
- With a half-life `h` (seconds until half the gap is left): `k = ln(2) / h`.
- Converting an old constant factor `f` that was tuned at `fps` frames per second: `k = -ln(1 - f) * fps`.
- It never reaches `T` (`e^(-k*t)` is never 0), so snap when the gap is smaller than a threshold you choose.

Why a constant factor is frame-rate dependent: `Lerp(x, T, 0.1f)` leaves `0.9^N` of the gap after `N` frames. After one
second that is `0.9^30 = 4.2 %` at 30 fps, `0.9^60 = 0.18 %` at 60 fps and `0.9^120 = 0.0003 %` at 120 fps: three
different games. (Passing `Time.deltaTime` itself as the factor is closer to a rate of 1 per second, so it is less
dependent on frame rate than a constant, but it is still only an approximation of `1 - e^(-k*dt)`: it is exact only as
`dt` goes to 0, and at 1 fps it already closes the whole gap in one frame.)

### Fixed-length tweens: normalized time

Keep `elapsed`, add the frame time, and use `t = elapsed / duration` in `0..1`. Reshape `t` with an easing function
`e(t)` where `e(0) = 0` and `e(1) = 1`, and blend `value = start + (end - start) * e(t)`. On the frame where
`elapsed >= duration` write exactly `end`: otherwise float rounding can leave the value at 9.998 instead of 10. Read the
start value **once**, when the tween begins, so a tween can start from wherever the object is now.

### Trade-offs, short

- `MoveTowards` is linear and starts and stops abruptly: good for health bars and speed limits, poor for feel.
- `SmoothDamp` has a velocity you must store (`ref`); `SpringDamper` holds it for you and is a small class you can read.
  `SmoothDamp` is Unity's tested implementation (its docs say it is based on *Game Programming Gems 4*, chapter 1.10).
  Mine is a plain semi-implicit spring with sub-stepping; I have not compared its curve against `SmoothDamp`.
- Easing is for fixed durations. Following a moving target is not a tween: it never has an end time.

## Install

1. Copy `Scripts` from this folder to `Assets/Code101/Tweening/` in your project (keep the `Runtime` subfolder).
2. Unity creates the `.meta` files and compiles the `Code101.Tweening` assembly. No package is needed:
   `Awaitable` is part of the engine in Unity 6, and `CanvasGroup` and `SpriteRenderer` are engine modules.
3. In your own assembly definitions, add a reference to `Code101.Tweening` (by name). Projects without asmdefs need
   nothing.

## Set up

Build the demo scene by hand so every field is explicit.

1. Create a new scene. Select the Main Camera and set Position to `0, 1, -10` (the default) so the XY plane around the
   origin is visible.
2. `GameObject > 3D Object > Cube`. Rename it `PopButton`, Position `-4, -2, 0`.
3. `GameObject > 3D Object > Sphere` three times. Name them `Target` (Position `0, 1, 0`, Scale `0.3, 0.3, 0.3`),
   `DecayFollower` (Position `0, 1, 0`, Scale `0.5, 0.5, 0.5`) and `SpringFollower` (Position `0, 1, 0`, same scale).
   Give the followers different materials so you can tell them apart.
4. `GameObject > UI > Panel` (in some newer 6000.x editors the legacy UI items sit under `UI (Legacy)`). Select the new
   `Panel`, `Add Component > Canvas Group`, set Alpha to `0`.
5. `GameObject > Create Empty`, name it `TweenDemo`, `Add Component > Tween Demo`.
6. Drag the objects into the fields: Button = `PopButton`, Panel = the Canvas Group, Target, Decay Follower,
   Spring Follower.
7. Leave the other fields at their defaults (see **Rules and numbers**) and press Play.

## Use it

### Fixed-length tweens with `Awaitable`

```csharp
using System.Threading;
using Code101.Tweening;
using UnityEngine;

public sealed class Door : MonoBehaviour
{
    [SerializeField] private Transform _panel;

    private async void Start()
    {
        CancellationToken token = destroyCancellationToken;
        try
        {
            await _panel.MoveToAsync(new Vector3(0f, 2f, 0f), 0.4f, Ease.OutCubic, token);
            await _panel.ScaleToAsync(Vector3.one * 1.2f, 0.2f, Ease.OutBack, token);
        }
        catch (System.OperationCanceledException)
        {
            // Destroyed while tweening: the tween stopped before its final value.
        }
    }
}
```

`async void Start` is the one place `async void` is acceptable: a Unity message is an event boundary. Everything else
returns `Awaitable` and is awaited.

### Restart on every trigger with `TweenSlot`

```csharp
using Code101.Tweening;
using UnityEngine;

public sealed class HoverPulse : MonoBehaviour
{
    private TweenSlot _slot;

    private void Awake()
    {
        _slot = new TweenSlot(destroyCancellationToken);
    }

    public async void OnHoverEnter()
    {
        bool completed = await _slot.RunAsync(token =>
            transform.ScaleToAsync(Vector3.one * 1.1f, 0.12f, Ease.OutQuad, token, unscaledTime: true));
        if (completed)
        {
            Debug.Log("Pulse finished");
        }
    }
}
```

Calling `OnHoverEnter` again cancels the running tween first, so the new one starts from the current scale and two tweens
never write the same property. To *complete* instead of abandoning a tween, cancel it and write the end value yourself:
`_slot.Cancel(); transform.localScale = Vector3.one * 1.1f;`.

### Plain `float`: `FloatTween` in a test

```csharp
FloatTween tween = new(0f, 10f, 2f, Ease.OutQuad);
float halfway = tween.Advance(1f);   // 7.5: OutQuad(0.5) = 0.75
float end = tween.Advance(5f);       // 10 exactly; tween.IsDone is true
```

`FloatTween` never reads a clock, so a plain NUnit test can drive it with any frame times.

### Following: `ExpDecay` and `SpringDamper`

```csharp
// ExpDecay: one number, rate per second; stateless.
transform.position = Smoothing.ExpDecay(transform.position, _goal.position, 8f, Time.deltaTime);

// SpringDamper: keeps velocity. One spring per axis.
private SpringDamper _springX = new(0f, 0.3f);

private void Update()
{
    float x = _springX.Update(_goal.position.x, Time.deltaTime);
}
```

Unity's own versions are `Mathf.SmoothDamp(current, target, ref velocity, smoothTime, maxSpeed, deltaTime)` and
`Vector3.SmoothDamp(...)` with the same shape; keep the velocity in a field and pass it by `ref`. `maxSpeed` caps the
speed. The docs say the algorithm tries to avoid overshooting and that `smoothTime` is the approximate time to arrive.
`MoveTowards` is `current = Mathf.MoveTowards(current, target, speed * Time.deltaTime)`.

### Designer-authored easing with `AnimationCurve`

```csharp
[SerializeField] private AnimationCurve _curve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

private Awaitable SlideAsync(Transform target, Vector3 to, CancellationToken token)
{
    Vector3 from = target.position;
    return TweenRunner.TweenAsync(
        0f, 1f, 0.5f, Ease.Linear,
        t => target.position = t >= 1f ? to : Vector3.LerpUnclamped(from, to, _curve.Evaluate(t)),
        false, target, token);
}
```

The runner supplies a linear `t`; the curve reshapes it. A curve may go above 1 or below 0 (overshoot), which is why the
blend uses `LerpUnclamped`. Make the last key `(1, 1)`; the `t >= 1f` branch guarantees the end anyway.

### Scaled and unscaled time

`Time.deltaTime` is multiplied by `Time.timeScale`, so a tween driven by it freezes while the game is paused with
`timeScale = 0`. Menus and pause-screen fades must use `Time.unscaledDeltaTime`. Every helper here takes
`unscaledTime`; `TweenDemo` fades its panel with `unscaledTime: true`. The follower code in `Update` uses scaled time
on purpose: a paused world should not move.

### Other value types

| Value | Do this | Note |
|-------|---------|------|
| Overshoot (Back, Elastic, curves that leave 0..1) | `LerpUnclamped` | `Lerp` clamps `t`, which flattens the overshoot. |
| One angle in degrees | `Mathf.LerpAngle(a, b, t)` | Takes the shortest way round; 1 to 190 degrees goes through 0 (the docs' example returns -170 at `t = 1`). |
| Rotation | `Quaternion.Slerp(a, b, t)` | Constant angular speed along the shortest path. `t` is clamped; `Quaternion.SlerpUnclamped` is not. |
| Rotation at constant speed | `Quaternion.RotateTowards` / `Mathf.MoveTowardsAngle` | Step in degrees per frame. |
| Colour | `Color.Lerp(a, b, t)` | Blends all four channels, including alpha. Fine for UI and sprites; blending in HSV is a separate technique. |
| Scale | Blend the whole `Vector3` from the start value | Read `localScale` once at the start, never rebuild it from a stored multiplier that may be stale. |

### Coroutine flavour

```csharp
private Coroutine _move;

private void Slide()
{
    if (_move != null)
    {
        StopCoroutine(_move);
    }

    _move = StartCoroutine(TweenCoroutines.MoveTo(transform, new Vector3(3f, 0f, 0f), 0.5f, Ease.InOutSine));
}
```

Coroutines also stop when the GameObject is deactivated; an `Awaitable` tween does not (see Common mistakes). The Unity
manual lists both stop conditions and notes that disabling the component does not stop a coroutine.

### Cancelling and what the caller sees

| Situation | `TweenAsync` / helpers | `TweenCoroutines.MoveTo` |
|-----------|------------------------|--------------------------|
| Finished | Last value delivered is exactly the end value; returns normally | Same |
| Token cancelled | Throws `OperationCanceledException`, **no final value** | You stopped it with `StopCoroutine`: no final value |
| Target destroyed | Returns normally, no final value, no write to the dead object | Ends quietly |
| Duration 0 | Waits one frame, then delivers the end value | Same |

`TweenSlot.RunAsync` catches the cancellation of its own token and returns `false`, so slot users never see the exception.

## Rules and numbers

| Name | Value | Why |
|------|-------|-----|
| `ExpDecay` rate (demo) | `8` per second | Closes 63 % in 0.125 s and 95 % in 0.375 s: a snappy follow. A starting point, not a measured value. |
| `SpringDamper` smooth time (demo) | `0.3` s | Like `smoothTime` of `SmoothDamp`; angular frequency is `2 / smoothTime`. |
| `SpringDamper.MinSmoothTime` | `0.01` s | Keeps the number of sub-steps bounded. |
| `SpringDamper` max frame time | `0.25` s | A hitch longer than this is treated as 0.25 s so the spring cannot run away. |
| `SpringDamper` sub-step rule | angular frequency times step at most `0.5` | Keeps the semi-implicit Euler step stable. |
| Pop (demo) | scale `1.3`, up `0.25` s `OutBack`, down `0.12` s `OutQuad` | Short enough to feel like feedback. Starting values. |
| Fade (demo) | `0.3` s `InOutSine`, unscaled | UI fades of roughly 0.1 to 0.3 s are a common starting point; tune by eye. |
| `Easing.BackOvershoot` | `1.70158` | Widely used Back constant; the curve overshoots about 10 percent. |
| Elastic periods | `2*pi/3` (In, Out) and `2*pi/4.5` (InOut) | Standard values in the published easing set. |
| Bounce | strength `7.5625`, divisor `2.75` | Standard values; they make the four parabolas join at `t = 1`. |

### Easing formulas

`t` is normalized time in `0..1`. All functions return `0` at `t = 0` and `1` at `t = 1`; `Evaluate` clamps `t` and
returns exactly 0 and 1 outside the open interval. I wrote these from the widely published easing set (Robert Penner's
equations, as listed on easings.net) and checked every row by hand at `t = 0`, `t = 0.5` (for the in-out forms) and
`t = 1`. Nothing has been run in Unity.

| Family | In | Out | InOut |
|--------|----|-----|-------|
| Linear | `t` | (same) | (same) |
| Sine | `1 - cos(t*pi/2)` | `sin(t*pi/2)` | `-(cos(pi*t) - 1) / 2` |
| Quad | `t^2` | `1 - (1-t)^2` | `t < 0.5`: `2t^2`; else `1 - (2-2t)^2 / 2` |
| Cubic | `t^3` | `1 - (1-t)^3` | `t < 0.5`: `4t^3`; else `1 - (2-2t)^3 / 2` |
| Quart | `t^4` | `1 - (1-t)^4` | `t < 0.5`: `8t^4`; else `1 - (2-2t)^4 / 2` |
| Quint | `t^5` | `1 - (1-t)^5` | `t < 0.5`: `16t^5`; else `1 - (2-2t)^5 / 2` |
| Expo | `2^(10t - 10)` | `1 - 2^(-10t)` | `t < 0.5`: `2^(20t - 10) / 2`; else `(2 - 2^(-20t + 10)) / 2` |
| Circ | `1 - sqrt(1 - t^2)` | `sqrt(1 - (t-1)^2)` | `t < 0.5`: `(1 - sqrt(1 - (2t)^2)) / 2`; else `(sqrt(1 - (2-2t)^2) + 1) / 2` |
| Back | `(s+1)t^3 - s*t^2` | `1 + (s+1)(t-1)^3 + s(t-1)^2` | with `c = 1.525*s`, `u = 2t`: `t < 0.5`: `u^2((c+1)u - c) / 2`; else `((u-2)^2((c+1)(u-2) + c) + 2) / 2` |
| Elastic | `-2^(10t-10) * sin((10t - 10.75) * p)` | `2^(-10t) * sin((10t - 0.75) * p) + 1` | `t < 0.5`: `-(2^(20t-10) * sin((20t - 11.125) * q)) / 2`; else `2^(-20t+10) * sin((20t - 11.125) * q) / 2 + 1` |
| Bounce | `1 - Out(1 - t)` | four parabolas, see below | `t < 0.5`: `(1 - Out(1 - 2t)) / 2`; else `(1 + Out(2t - 1)) / 2` |
| Smoothstep | `3t^2 - 2t^3` | | |
| Smootherstep | `6t^5 - 15t^4 + 10t^3` | | |

Constants: `s = 1.70158`, `p = 2*pi/3`, `q = 2*pi/4.5`.

Bounce Out, with `n = 7.5625` and `d = 2.75`:

| Range of `t` | Value |
|--------------|-------|
| `t < 1/d` | `n * t^2` |
| `t < 2/d` | `n * (t - 1.5/d)^2 + 0.75` |
| `t < 2.5/d` | `n * (t - 2.25/d)^2 + 0.9375` |
| otherwise | `n * (t - 2.625/d)^2 + 0.984375` |

End-point checks worth knowing:

- Expo and Elastic **do not** hit exactly 0 and 1 at the ends by formula (`2^-10` is about 0.001), so the code
  returns 0 and 1 at the ends explicitly; `Evaluate` does this for every curve.
- Back In at `t = 1`: `(s+1) - s = 1`. Back Out at `t = 0`: `1 - (s+1) + s = 0`. Both in-out forms give `0.5` at `t = 0.5`.
- Bounce Out at `t = 1`: `n * (1 - 2.625/2.75)^2 + 0.984375 = 0.015625 + 0.984375 = 1`.
- Smootherstep at `t = 1`: `6 - 15 + 10 = 1`.

## Demo scene

Menu: `Code101 > Demo Scenes > Tweening` (the Editor code is in `Scripts/Editor`; copy the whole `Scripts` folder, not only
`Runtime`). It builds `Assets/Code101/Tweening/Demo/TweeningDemo.unity` with code, saves it and opens it. It replaces
the open scene (you are asked to save first) and adds nothing to Build Settings. The scene fades its panel with a
`CanvasGroup`, so the builder adds a minimal uGUI canvas with one `Image`; the Editor assembly therefore references
`UnityEngine.UI` (package Unity UI, `com.unity.ugui`, part of the default Unity 6 templates). Nothing needs an
`EventSystem` and no input package is used: the followers chase a target that orbits automatically.

| GameObject | Scripts on it | What it is |
|------------|---------------|------------|
| `Main Camera` | none | Orthographic, size 5, dark background. |
| `EaseRow` | `TweenEaseRow` | Parent of seven squares named `Square_<Ease>`: Linear, InOutQuad, OutCubic, OutExpo, OutBack, OutElastic, OutBounce. |
| `PopButton` | none | Yellow square that `TweenDemo` scales with `Ease.OutBack`. |
| `Target`, `DecayFollower`, `SpringFollower` | none | White dot (orbits), green dot (`ExpDecay`), orange dot (`SpringDamper`). |
| `FadeCanvas` / `FadePanel` | `CanvasGroup` on `FadePanel` | Blue panel top right, alpha 0 at the start. |
| `TweenDemo` | `TweenDemo` | Auto play on: show panel, pop, hide panel, 1.5 s apart. Orbit radius 1.8, speed 1.2. |
| `DemoPanel` | `TweenDemoPanel` | IMGUI overlay top left: instructions, a status line, three buttons. |
| `DemoControls` | `TweenDemoControls` | Methods the buttons call. |

`TweenEaseRow`, `TweenDemoPanel` and `TweenDemoControls` exist only for this scene; they use the same
`TweenSlot`, `TweenRunner` and `Easing` as your code would.

What to do in Play mode:

1. Watch the top row: the squares restart together, drop the same distance in 1.6 s with their own ease (the name is drawn
   above each), hold for 0.8 s, then restart. Back, Elastic and Bounce should pass or bounce around the end point,
   the others should not.
2. Watch the lower left: the green dot should follow the white dot with a fixed lag and no overshoot; the orange dot
   should trail further and take bends more smoothly.
3. Watch the auto play loop: the blue panel fades in, the yellow square pops, the panel fades out.
4. Press `Replay`: the row restarts from the top and the yellow square pops again.
5. Press `Pause (timeScale 0/1)`: the row, the pop and the dots should freeze (the orbit uses `Time.time`). Press it again to
   resume. Auto play also waits, because its waits use scaled time; a fade that is already running finishes, because
   `TweenDemo` fades with unscaled time.
6. While paused, press `Toggle unscaled time`: the row restarts and keeps running with timeScale 0. Toggle again and it
   freezes again at the next restart. The status line shows the current values.

Leaving Play mode with the game paused resets `Time.timeScale` to 1 (`TweenDemoControls.OnDestroy`).
Status: derived from the code, not yet played; the maintainer verifies it in Unity.

## Common mistakes

| Mistake | What happens | Fix |
|---------|--------------|-----|
| `Lerp(current, target, Time.deltaTime)` as a "tween" | Eases out, never arrives, feel changes with frame rate | Use `t = elapsed / duration`, or `ExpDecay` for following. |
| Forgetting the final snap | Ends at 9.998 | Write the end value when `elapsed >= duration` (`FloatTween` does). |
| Reading the start value every frame | A new tween that restarts from "now" every frame never finishes | Read it once. |
| Two tweens on one property | They fight; the result flickers | One `TweenSlot` per property group. |
| Tween running after `Destroy` | `MissingReferenceException`, or a stale write to a recycled object | Pass `destroyCancellationToken`; the helpers also stop if the target is destroyed. |
| Tween running on a deactivated object | `Awaitable` tweens are not tied to deactivation (the docs say `destroyCancellationToken` is raised when the MonoBehaviour is destroyed); coroutines do stop, so expect the tween to keep writing | Cancel in `OnDisable` (`_slot.Cancel()`) if the object may be pooled or hidden. |
| Pause menu fade frozen | `Time.deltaTime` is 0 when `timeScale = 0` | `unscaledTime: true`. |
| Lerp on Euler angles | Spins the long way round or flips at 360 | `LerpAngle` per angle, or `Quaternion.Slerp`. |
| `Lerp` with a Back or Elastic ease | The overshoot is clamped away | `LerpUnclamped` (the movement and scale helpers already do). |
| Reading `destroyCancellationToken` after destruction | The docs say the token must be cached **before** the object is destroyed | Read it in `Awake` and keep it (`TweenSlot` stores it). |
| Using `renderer.material.color` for a fade | Creates a material instance you must destroy | `SpriteRenderer.color` (used here) or a `MaterialPropertyBlock`. |
| Judging smoothness in the Editor | Editor stutter is not a build | Check in a development build and the Profiler before changing code. |

## Performance and lifetime

- `FloatTween.Advance`, every function in `Easing`, `Smoothing` and `SpringDamper` allocate nothing: no delegates,
  no LINQ, no strings. `Easing.Evaluate` is a `switch`, not an array of delegates.
- Starting a tween with the helpers allocates once: a `FloatTween`, a closure and an `Action<float>`. A `TweenSlot` run
  also allocates a linked `CancellationTokenSource` and a `Func<CancellationToken, Awaitable>` if your lambda captures
  something. Nothing is allocated per frame by this code. Unity's console and PC guide warns that capturing lambdas
  allocate, so avoid starting thousands of tweens per frame this way.
- `Awaitable` instances are pooled according to the Unity docs, which also means they must be awaited only once. Every
  await in these scripts awaits a fresh `Awaitable` exactly once. I have **not** measured whether the compiler-generated
  async state machines allocate in a player build; profile before you claim zero garbage.
- Every `TweenSlot` run disposes its `CancellationTokenSource` when the tween finishes, is cancelled or is replaced. The
  source is linked to the owner token, and disposing it removes that link, so the owner's token does not keep a growing
  list of old registrations.
- On cancellation or destruction the tween stops **before** its next write: the code checks the token and the target
  after every frame wait, so a cancelled tween never writes a late value. This relies only on the check, not on how
  `NextFrameAsync` reports cancellation.
- Everything runs on the main thread. A tween started from a background thread is not supported.
- Each tween waits per frame with `Awaitable.NextFrameAsync`; many hundreds of simultaneous tweens means many
  continuations per frame. I did not benchmark the break-even point against a coroutine or a library.

### Not confirmed (nothing was compiled or run)

- Whether `Awaitable.NextFrameAsync(cancellationToken)` itself throws `OperationCanceledException` when cancelled
  (the scripts do not depend on it; they check the token after every wait).
- That `System.MathF` (used by `Easing`, `Smoothing`, `FloatTween`, `SpringDamper`) is available in the Unity 6000.0
  scripting profile. It is part of .NET Standard 2.1, which Unity supports; replace it with `Mathf` if it does not compile.
- Whether the compiler-generated async state machines allocate in a player build (see above).
- The exact `GameObject > UI > Panel` menu path in your 6000.x editor, and the exact path of the Pretzel `tween` package.

### When a library is worth it

> Use a library such as LitMotion when you have many simultaneous tweens, sequences (append, join, insert, delays,
> loops), per-tween callbacks, a Debugger window, or a zero-allocation guarantee that you can verify. LitMotion
> (annulusgames, MIT) builds on structs and Burst, documents zero allocation for its built-in `BindTo...` methods and
> the state-passing `Bind` overload, and gives you handles with `Cancel`/`Complete`. The cost is a package, a handle
> lifetime to manage (`AddTo`) and an API to learn. The plain code on this page is enough for a handful of UI
> and feedback tweens. See the LitMotion page later in this section (wave 5, not written yet).

## Try it

About 10 minutes.

1. Do the **Set up** steps and press Play. **Expected**: the panel fades in at once over 0.3 s; 1.5 s later the cube
   grows past its size, settles, and goes back to scale 1 (the back ease overshoots); 1.5 s after that the panel fades
   out; 1.5 s later the loop repeats. The two spheres chase the orbiting target.
2. Select `TweenDemo` in the Hierarchy. Right-click its Inspector header (or use the three dots) and choose `Pop` five
   times quickly. **Expected**: the cube restarts its pop each time and never jitters; no console errors.
3. In the Inspector change `Decay Rate` to `2` and `Spring Smooth Time` to `0.8`. **Expected**: both followers lag
   further behind the target. Watch how each one turns at the far side of the orbit; the spring carries velocity, the
   decay follower does not, so their paths differ.
4. Prove the frame-rate claim. Add this to `TweenDemo.Awake`, press Play, and compare the three spheres at `10`
   and at `60`:

   ```csharp
   Application.targetFrameRate = 10;
   ```

   Make a third sphere that follows with `Vector3.Lerp(position, goal, 0.1f)` per frame. **Expected**: that naive
   follower trails far behind at 10 fps compared with 60 fps; the `ExpDecay` follower trails about the same at both.
   (`Application.targetFrameRate` limits the frame rate; vsync on `QualitySettings` can override it, so turn vsync off
   in `Edit > Project Settings > Quality` if it has no effect.)
5. Change `Ease.OutBack` in `TweenDemo.PopSequenceAsync` to `Ease.OutElastic` and `Ease.OutBounce`. **Expected**: the
   pop wobbles or bounces and still ends at exactly the rest scale.
6. Pause with `Time.timeScale = 0` (for example from a temporary line in `Update`) and invoke `Show panel` and
   `Hide panel`. **Expected**: the panel still fades because the fade uses unscaled time, while the world stands still.

## With Pretzel

The tested easing code lives in the Pretzel `tween` package
([Packages/com.uee03.pretzel.tween](https://github.com/Uee03/Pretzel/tree/main/Packages/com.uee03.pretzel.tween)), which also has
adapters for LitMotion in the `integrations` package. Differences from this page: Pretzel is the
tested reference and uses its own namespaces and assembly names; these scripts are standalone, so a topic folder can be
copied without anything else. Nothing here depends on it.

## Sources

- John French, *The right way to Lerp in Unity (with examples)*, Game Dev Beginner, published 2020, updated May 2024:
  <https://gamedevbeginner.com/the-right-way-to-lerp-in-unity-with-examples/>. Used for: the wrong-way Lerp, `t =
  elapsed / duration`, the final snap, caching the start value, easing by reshaping `t`, `MoveTowards`, `SmoothDamp`. The
  exponential factor `1 - exp(-rate * dt)` and its derivation are **not** from the article; they are mine, as marked.
- Unity Scripting API 6000.0: `Awaitable`, `Awaitable.NextFrameAsync`, `Awaitable.WaitForSecondsAsync`,
  `MonoBehaviour.destroyCancellationToken`, `Mathf.SmoothDamp`, `Vector3.SmoothDamp`, `Mathf.LerpUnclamped`,
  `Mathf.LerpAngle`, `Quaternion.Slerp`, `Quaternion.SlerpUnclamped`; manual: *Asynchronous programming with the Awaitable
  class* and *Write and run coroutines*. See <https://docs.unity3d.com/6000.0/Documentation/ScriptReference/>.
- *Optimize your game performance for consoles and PCs (Unity 6 edition)*, Unity e-book: garbage collection, closures
  and lambdas that capture allocate, cache yield instructions. Used for the performance notes only.
- Denis Kondratev, *Leveling Up Your Unity Coroutines*, DZone, 2023: caching yield instructions, keeping the
  `Coroutine` handle so you can stop it, giving loops an exit condition. Used for the coroutine flavour notes.
- Easing formulas: the standard set associated with Robert Penner and listed on <https://easings.net/>. The code and
  tables were written and checked by hand, not copied.
- LitMotion: <https://github.com/annulusgames/LitMotion> (only mentioned, never used by these scripts).
- More: [STYLE.md](../../STYLE.md), [SOURCES.md](../../SOURCES.md).

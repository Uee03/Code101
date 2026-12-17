# Interfaces in Unity

Let one piece of code talk to many kinds of objects through a small role ("anything damageable") without knowing their
concrete types, and keep the rules testable outside Unity. Level: intermediate.

> Status: compiles on Unity 6000.6.12f1 (batch mode) and the plain C# logic passed a 103-check smoke test there; not yet played in the Editor, not yet compiled on 6000.0. Targets Unity 6000.0 and newer. Packages: none.

## What you get

Copy `Scripts/Runtime` (assembly `Code101.Interfaces`) and, if you want the Inspector drawer, `Scripts/Editor`
(assembly `Code101.Interfaces.Editor`).

| Script | What it does |
|--------|--------------|
| `IDamageable`, `DamageInfo`, `DamageType` | The "can be hit" role. `DamageInfo` is an immutable class: amount, source, type. |
| `IHealth` | A read-only view (current, max, dead) plus `Changed` and `Died` events, for HUD, AI and score code. |
| `IInteractable` | Second small role (prompt text, `Interact`) to show that one object can have several roles. |
| `ITickable`, `HealthRegeneration` | A one-method interface and a plain C# class that uses it. |
| `IClock`, `UnityClock`, `ManualClock` | Time source. `UnityClock` reads `Time.timeAsDouble`; `ManualClock` is a test fake that only moves when told. |
| `Health` | Plain C# rules: clamping, `Died` raised once, optional invulnerability window. No MonoBehaviour. |
| `HealthBehaviour` | Thin MonoBehaviour adapter: builds a `Health`, forwards `IDamageable`/`IHealth`, applies damage modifiers. |
| `IDamageModifier`, `FlatArmor`, `TypeResistance` | Plain C# strategies stored with `[SerializeReference]`. |
| `InterfaceLookup` | `TryGetOnCollider<T>`: finds a role on a collider (or on its Rigidbody's GameObject). |
| `DamageOnTouch`, `Projectile` | Layer-based hit example; fly forward and damage any `IDamageable`. |
| `InterfaceReferenceBase`, `InterfaceReference<T>` | Inspector field that stores a `UnityEngine.Object` and exposes it as `T`. |
| `HealthWatcher` | Subscribes to any `IHealth` picked in the Inspector; shows the event side and the null-check helper. |
| `UnityNullCheck` | `IsNull` / `IsAlive` that work for interface references to destroyed Unity objects. |
| `Editor/InterfaceReferenceDrawer` | UI Toolkit `PropertyDrawer` (`CreatePropertyGUI`) with an `ObjectField` that validates the interface. |
| `InterfacesDemoLauncher`, `InterfacesDemoPanel` | Demo scene only: fires copies of a projectile template at three targets; IMGUI overlay with health lines and buttons. |
| `Editor/InterfacesDemoSceneBuilder` | Menu item `Code101 > Demo Scenes > Interfaces` that builds the demo scene by code. |

## Why

A projectile hits a crate, an enemy and the player. The first version most people write asks "what are you?":
check the tag, fetch the concrete component, call a method that is named differently on each class. Every new target
means another `else if` in the projectile, and the projectile now depends on `Crate`, `Enemy` and `PlayerHealth`.

```csharp
// Before: the attacker knows every victim.
private void OnTriggerEnter(Collider other)
{
    if (other.tag == "Enemy") { other.GetComponent<Enemy>().hitPoints -= 10; }
    else if (other.tag == "Crate") { other.GetComponent<Crate>().Break(); }
    else if (other.tag == "Player") { other.GetComponent<PlayerHealth>().Hit(10); }
    Destroy(gameObject);
}
```

The "after" inverts the dependency (the D in SOLID, dependency inversion): the attacker depends on one small
abstraction, and each victim implements it. Nothing in `DamageOnTouch` mentions a crate or an enemy.

```csharp
// After: the attacker knows one role.
if (InterfaceLookup.TryGetOnCollider(other, out IDamageable target))
{
    target.TakeDamage(new DamageInfo(_amount, gameObject, _damageType));
}
```

The same refactor removes the string tags (typo-prone, one tag per object) in favor of layers, which the physics
matrix can filter before your code runs. The beginner hit-system article cited below is a good "before" example: tag
compare, destroy the projectile, hit points as a counter, all inside one enemy class.

**Interface segregation (the I).** Keep interfaces small and shaped by the caller. A HUD needs `IHealth` (read
only); an attacker needs `IDamageable` (write only); neither needs the other. A barrel should not have to implement
`Move` to be shootable. Name them `I` + capability, as the C# style guide e-book suggests.

**Interface, abstract class or composition?**

| Tool | Use it when | Cost |
|------|-------------|------|
| Interface | Unrelated classes share one capability, or a caller must be swapped for a fake (clock, input, audio). | No shared code or fields; every implementer repeats its own. A change to the interface breaks all implementers. |
| Abstract class | There is a real "is a" family with shared state and logic (an `Enemy` base). | One base class only; deep hierarchies get rigid. |
| Composition | A behavior can live in a separate object that others hold (`Health`, a strategy, a modifier). | One more object to wire up. |

The design-patterns e-book's rule of thumb matches: an abstract base for the core identity and shared logic, interfaces
for optional abilities. In this topic composition does most of the work: `HealthBehaviour` *has* a `Health`; it is not
a subclass of anything.

**Not every class needs an interface.** An interface earns its place at a substitution boundary: a spot where you
really have two or more implementations (crate vs enemy), or where a fake makes tests possible (`IClock`). One class
with one implementation and one caller (`HealthRegeneration` takes the concrete `Health` on purpose) gets nothing
from an interface except more files. Add it the day the second implementation appears.

**Testability.** `Health` needs time for its invulnerability window. If it read `Time.time` directly it could only
run inside Unity, in real time. It takes an `IClock` instead, so a test passes a `ManualClock` and moves time by hand.
This is the same idea the style guide e-book calls keeping MonoBehaviours thin: rules in plain C#, time and input as
parameters.

```csharp
// Edit Mode test (NUnit). No scene, no waiting.
[Test]
public void Hits_inside_the_invulnerability_window_are_ignored()
{
    ManualClock clock = new();
    Health health = new(100f, clock, 0.5f);
    DamageInfo hit = new(10f, null, DamageType.Physical);

    health.TakeDamage(hit);
    health.TakeDamage(hit);
    Assert.AreEqual(90f, health.Current);

    clock.Advance(0.6);
    health.TakeDamage(hit);
    Assert.AreEqual(80f, health.Current);
}

[Test]
public void Overkill_clamps_to_zero_and_raises_Died_once()
{
    Health health = new(10f, new ManualClock());
    int deaths = 0;
    health.Died += _ => deaths++;

    health.TakeDamage(new DamageInfo(25f, null, DamageType.Fire));
    health.TakeDamage(new DamageInfo(25f, null, DamageType.Fire));

    Assert.AreEqual(0f, health.Current);
    Assert.AreEqual(1, deaths);
}
```

The expected values were derived by reading `Health`; the tests have not been run. To run them, install the Test
Framework package if it is missing, create an Edit Mode test assembly from the Test Runner window and add
`Code101.Interfaces` to that assembly's Assembly Definition References. [verify] The exact Test Runner menu names
were not checked against the 6000.0 manual.

## Install

1. Copy the whole `Scripts` folder into your project, for example to `Assets/Code101/Interfaces/`. You now have
   `Assets/Code101/Interfaces/Scripts/Runtime` and `.../Scripts/Editor`.
2. Wait for the compile. Unity builds two assemblies from the two `.asmdef` files: `Code101.Interfaces` (runtime) and
   `Code101.Interfaces.Editor` (Editor platform only, references the runtime one).
3. No package install is needed. The scripts use `UnityEngine`, `UnityEditor` and UI Toolkit only.

## Set up

Build the example scene by hand. No scene file is shipped.

1. Create the layer. **Edit > Project Settings > Tags and Layers**. Under **Layers**, type `Damageable` into
   **User Layer 6** (any free user layer works).
2. Create the crate. **GameObject > 3D Object > Cube**. Name it `Crate`, position `(0, 0.5, 6)`, set **Layer** (top right of
   the Inspector) to `Damageable`. **Add Component > HealthBehaviour**: **Max Health** `20`, tick **Destroy On Death**.
3. Create the enemy. **GameObject > 3D Object > Capsule**. Name it `Enemy`, position `(3, 1, 6)`, **Layer** `Damageable`.
   Add `HealthBehaviour`: **Max Health** `30`, tick **Destroy On Death**. Under **Modifiers**, **Element 0** is a
   `FlatArmor`: set **Reduction** to `2`.
4. Create the player. **GameObject > 3D Object > Capsule**. Name it `Player`, position `(-3, 1, 6)`, **Layer**
   `Damageable`. **Add Component > Rigidbody**: tick **Is Kinematic**, untick **Use Gravity**. Add `HealthBehaviour`:
   **Max Health** `10`, leave **Destroy On Death** off. Add `HealthWatcher` and drag the `Player` object (or its
   `HealthBehaviour` component) onto its **Health** field. The drawer stores the component.
5. Create a projectile. **GameObject > 3D Object > Sphere**. Name it `Projectile`, position `(0, 0.5, 0)`, scale
   `(0.3, 0.3, 0.3)`, rotation `(0, 0, 0)` (its forward axis, +Z, points at the crate). Add **Rigidbody**, untick
   **Use Gravity**. Add `Projectile` (**Speed** `12`, **Lifetime Seconds** `5`) and `DamageOnTouch`: **Amount** `20`,
   **Damage Type** `Physical`, **Target Layers** only `Damageable`, **Destroy On Hit** on.
6. Duplicate the projectile (**Ctrl+D**) twice. Set one to position `(3, 1, 0)` with **Amount** `31`; set the other to
   `(-3, 1, 0)` with **Amount** `10`.
7. Optional: tag something and fill **Required Tag** on one projectile to see the tag filter combine with the layer
   filter. Tags must exist first (**Tags and Layers > Tags**).

## Use it

### Roles on your own classes

```csharp
public sealed class Barrel : MonoBehaviour, IDamageable, IInteractable
{
    public string Prompt => "Roll";

    public void TakeDamage(DamageInfo info) { /* explode */ }

    public void Interact(GameObject interactor) { /* push */ }
}
```

One class, two roles. Callers see only the role they asked for. Or reuse `HealthBehaviour` and skip writing a new
class at all.

### Finding a role on what you hit

```csharp
private void OnTriggerEnter(Collider other)
{
    if (InterfaceLookup.TryGetOnCollider(other, out IInteractable thing))
    {
        _prompt = thing.Prompt;
    }
}
```

`TryGetComponent<T>` is the pattern: it returns a bool, so there is no null check to forget, and the Unity reference
says it does not allocate in the Editor when the component is missing (the page does not promise anything for player
builds). `GetComponent<IDamageable>()` also works with interfaces in practice, but the 6000.0 reference page for
`GetComponent` does not spell out interface support [verify], and both calls search the GameObject every time.
Cache when the same object is hit often, for example in `Awake` for your own object:

```csharp
private IDamageable _self;

private void Awake()
{
    TryGetComponent(out _self);
}
```

Two more facts from the reference: the search is confined to that one GameObject (not parents or children), and
when several components match, which one you get is not defined. Do not put two `IDamageable` components on one
object; if you need to find all, use `GetComponents`. `InterfaceLookup` adds one thing: if the collider has no
role itself it looks at `Collider.attachedRigidbody`'s GameObject, so a child collider under a Rigidbody root works.

### Layers first, tags only when you must

`DamageOnTouch` checks the other object's layer against a `LayerMask`:
`(_targetLayers.value & (1 << other.gameObject.layer)) != 0`. Layers are integers, set in the Inspector, and the
Physics collision matrix can stop contacts before any callback runs. A tag is a string: use it only for a different
question ("is this the player?") with `CompareTag("Player")`, never `other.tag == "Player"`. The `CompareTag(TagHandle)`
overload, per the reference, can be faster when the handle is reused. Whether the string overload allocates less than
`.tag` is commonly claimed; the 6000.0 `CompareTag` page does not state it [verify], so no speed claim is made here.

### Serializing an interface field

Unity does not draw or serialize a field whose type is an interface, even with `[SerializeField]`; the serialization
rules list the supported field types and interfaces are not among them. Three options:

1. Serialize a concrete `Component` and cast at runtime (works, but the field accepts anything).
2. `InterfaceReference<T>`: stores a `UnityEngine.Object`, so Unity serializes it as a normal object reference. The
   drawer rejects objects that do not implement `T`, and replaces a dropped GameObject with its first matching
   component.
3. `[SerializeReference]` for plain C# (non-Unity) classes.

```csharp
[SerializeField] private InterfaceReference<IHealth> _health;   // component references

if (_health.TryGetValue(out IHealth health))
{
    health.Died += OnDied;
}
```

What `[SerializeReference]` can and cannot do, from the 6000.0 `SerializeReference` reference page:

| Supported | Not supported |
|-----------|---------------|
| Fields typed as a class, abstract class, interface or `System.Object` | Values that derive from `UnityEngine.Object` (no `GameObject`, `MonoBehaviour`, `ScriptableObject`) |
| Instances of a `[Serializable]` class that derives from the field type | Value types (ints, structs) and `Dictionary` |
| `null` (by-value serialization cannot store null) | Assigning a `List<T>` to a `System.Object` field; declare the field as `List<T>` |
| Arrays and `List<T>`: the attribute applies to the elements | Sharing one instance across two host objects: each host gets its own copy |

Other facts from the same page: it costs more storage and load time than by-value serialization, so use it only for
polymorphism, null, or shared references; if the type of a stored instance is later removed, Unity loads `null` and
keeps the data. `HealthBehaviour` uses it for `List<IDamageModifier>` with `FlatArmor` and `TypeResistance`.
Two points are not confirmed: whether 6000.0 shows a type picker in the Inspector for a null or empty
`[SerializeReference]` entry [verify] (the page documents assigning from code or a field initializer, which is why
`HealthBehaviour` starts with one `FlatArmor` and offers `AddModifier`), and any limits for generic types, which the
pages read for this topic do not mention [verify]. Likewise, serializing the generic class
`InterfaceReference<T>` as a plain field relies on Unity serializing closed generic classes; the 6000.0 rules page
does not mention generics either way [verify], so the first Inspector check in **Try it** matters.

`InterfaceReference<T>` (UnityEngine.Object references) and `[SerializeReference]` (plain classes) solve different
problems and cannot hold each other's values.

### Plain C# polymorphism: modifiers

```csharp
HealthBehaviour health = GetComponent<HealthBehaviour>();
health.AddModifier(new TypeResistance(DamageType.Fire, 0.25f));   // fire does a quarter
```

`IDamageModifier` is a strategy: one small method, swapped per instance. It is the same shape as the delegate and
strategy objects in the ScriptableObjects e-book, but as a plain class. Use a ScriptableObject strategy when designers
should pick it as an asset; use `[SerializeReference]` when it belongs to one prefab.

### Explicit implementation

```csharp
public sealed class Door : MonoBehaviour, IInteractable
{
    string IInteractable.Prompt => "Open";

    void IInteractable.Interact(GameObject interactor) { Open(); }

    public void Open() { /* ... */ }
}
```

Explicit members are reachable only through the interface type, not through a `Door` variable. Use this to resolve a
name clash between two interfaces or to keep a rarely used member off the class's public surface. Do not use it as
the default: it hides the method from IntelliSense on the class and from anything that looks for public methods on
the component type (for example, a UnityEvent method list is built from the component's public methods; not verified
for explicit members [verify]).

### Default interface methods: avoid

C# 8 added interface methods with a body. Unity's 6000.0 compiler page says Unity uses C# 9.0 and lists the C# 9
features it does not support; default interface methods are not in that list. That page says nothing about how the
runtime and IL2CPP handle them, and this topic did not test it [verify]. Even if it compiles, avoid them: the method
is callable only through the interface type, it makes "which implementation runs" harder to read, and two interfaces
with the same default cause an ambiguity you must resolve by hand. Alternatives:

```csharp
public static class HealthExtensions
{
    public static float Fraction(this IHealth health)
    {
        return health.Max > 0f ? health.Current / health.Max : 0f;
    }
}
```

An extension method gives the shared helper without touching the interface. If implementers share real state, use an
abstract base class.

### Events or interfaces?

| Direction | Use | Example here |
|-----------|-----|--------------|
| "Do this to that one thing" (command or query, caller knows the target) | Interface method | `IDamageable.TakeDamage` |
| "This happened" (announce to anyone who cares, publisher knows nobody) | Event | `IHealth.Died`, `Changed` |

The attacker tells; the health announces. `HealthWatcher` reacts to `Died` without knowing it is attached to a player.
Do not make the attacker raise a "Hit" event for the victim to listen to: you lose the guarantee that exactly one
thing handles it. Do not make the HUD poll `IHealth` every frame if `Changed` can tell it. If you want the
announcement to cross scenes or objects that hold no reference to each other, see the event channels in the
[ScriptableObjects topic](../02-scriptable-objects/README.md).

### The Unity null check pitfall

`UnityEngine.Object` overloads `==` so that a destroyed object compares equal to `null`. That overload is picked only
when the compile-time type is a `UnityEngine.Object` type. Through an interface variable the compiler uses plain
reference equality, which still sees the (dead) C# wrapper as non-null. `?.`, `??` and `is null` skip the overload too.

```csharp
IDamageable target = crate.GetComponent<HealthBehaviour>();
Destroy(crate);          // destroyed at the end of the frame
// next frame:
bool wrong = target == null;                     // false: reference is still there
bool right = UnityNullCheck.IsNull(target);      // true: it is a destroyed Unity object
```

`UnityNullCheck.IsNull` is `value is UnityEngine.Object o ? o == null : value == null`, written out. Use it whenever
an interface reference can outlive the object it points at: a cached target, a subscribed `IHealth` (see
`HealthWatcher.OnDisable`), or `DamageInfo.Source`, which may be a projectile that is gone by the time a handler
reads it. `InterfaceReference<T>.Value` does the right check for you, because it tests the stored
`UnityEngine.Object` first. Better still: avoid holding interface references to Unity objects for long.

## Rules and numbers

| Rule | Value | Why |
|------|-------|-----|
| Interface size | 1 to 5 members (`IDamageable` has 1, `IHealth` has 5) | Only what one kind of caller needs; small roles are easy to fake. |
| One role per interface | `IDamageable` (write), `IHealth` (read) | A HUD should not be able to hurt anything. |
| Where interfaces live | At boundaries with 2+ implementers or a test fake | Otherwise a plain class is simpler. |
| `Health` invulnerability default | 0 seconds | Off unless a design needs it; set in `HealthBehaviour`. |
| `HealthBehaviour` max health | at least 1 | `Health` throws for 0 or below. |
| `DamageOnTouch` defaults | Amount 10, layers Everything, destroy on hit | Set a real layer mask: Everything includes the shooter's own layer. |
| Time source | `Time.timeAsDouble` through `IClock` | Double precision over long sessions; reference says use it over `Time.time` in nearly all cases. |
| Modifiers order | list order, each gets the previous result | Put flat armor before multipliers if you want that order. |

## Demo scene

Menu: **Code101 > Demo Scenes > Interfaces** (needs `Scripts/Runtime` and `Scripts/Editor` in the project). It asks to
save modified scenes, then writes `Assets/Code101/Interfaces/Demo/InterfacesDemo.unity` plus five unlit material assets
(`Unlit/Color` shader) in the same folder, and opens the scene. Nothing is added to Build Settings. Running the menu
again overwrites the scene and reuses the materials. The scene uses 3D physics and an orthographic camera looking down
the Y axis, so the shots fly up the screen.

| GameObject | Components | Notes |
|------------|------------|-------|
| `Main Camera` | `Camera` (orthographic, size 5, solid dark background), `AudioListener` | Tag `MainCamera`, position `(0, 10, 3)`, rotation `(90, 0, 0)`. |
| `Crate` (cube, `(0, 0.5, 6)`) | `HealthBehaviour` | 20 HP, modifier list empty. |
| `Enemy` (capsule, `(3, 1, 6)`) | `HealthBehaviour` | 20 HP, modifiers `FlatArmor` (reduction 2), then `TypeResistance` (Physical x0.5). |
| `Player` (capsule, `(-3, 1, 6)`) | `HealthBehaviour`, `HealthWatcher` | 30 HP, regeneration 5 per second, modifier list empty. `HealthWatcher > Health` holds the `HealthBehaviour` through an `InterfaceReference<IHealth>`. |
| `Projectile Template` (sphere, scale 0.3, `(0, 0.5, 0)`) | `Rigidbody` (no gravity), trigger collider, `Projectile`, `DamageOnTouch` | Inactive. Amount 10, type `Physical`, target layers `Default` only, layer `Ignore Raycast` so shots ignore each other. |
| `Launcher` (flat cube) | `InterfacesDemoLauncher` | No collider. References the template, the three targets and the panel. |
| `Demo Panel` | `InterfacesDemoPanel` | Title, four instruction lines and three health lines (each an `InterfaceReference<IHealth>`). |

In Play mode:

1. Read the panel. It lists `Crate`, `Enemy` and `Player` with `current / max` health.
2. Click **Fire at crate** twice. Each click copies the template and sends it at the crate.
3. Click **Fire at enemy** repeatedly, then **Fire at player**, then click it quickly several more times.
4. Click **Reset**.

Expected, derived from the code: every shot deals 10 Physical damage through `IDamageable` only. The crate drops by 10
per hit and, at 0, is hidden by the launcher and shown as `dead`. The enemy takes 4 per hit (10 minus 2 armor, times 0.5),
so five hits kill it. The player drops by 10 per hit and heals 5 per second while alive, so one hit shows 20 / 30 and
then climbs back; quick hits that outpace regeneration (about four clicks in a second) kill it, and it stays visible,
shown as `dead`, because the launcher only hides the crate and the enemy. **Reset** shows hidden targets again and brings
all three to full health. [verify] The maintainer has not played this scene yet.

## Common mistakes

| Mistake | Fix |
|---------|-----|
| `[SerializeField] private IDamageable _target;` shows nothing in the Inspector | Use `InterfaceReference<IDamageable>`, or serialize a concrete component. |
| `target == null` on an interface reference after `Destroy` | Use `UnityNullCheck.IsNull(target)`. |
| `?.` on a Unity object behind an interface (`target?.TakeDamage(...)`) | Check with `UnityNullCheck`, or hold a concrete Unity type and use `if (x != null)`. |
| Interface for every class | Add one only at a real substitution boundary. |
| Two `IDamageable` components on one GameObject | One per object; which one `TryGetComponent` returns is not defined. |
| `GetComponent<IDamageable>()` in `Update` | Cache in `Awake`, or react to physics callbacks only. |
| Comparing `other.tag == "Enemy"` | Layers and `LayerMask`; `CompareTag` when a tag is really needed. |
| `Health` reading `Time.time` directly | Inject `IClock`; test with `ManualClock`. |
| Big interface (`IEnemy` with 12 members) | Split into roles: `IDamageable`, `IHealth`, `IMovable`. |
| Default interface methods for shared code | Extension method or abstract base class. |
| Unsubscribing from a dead object's event through an interface | Skip it when `UnityNullCheck.IsNull` is true. |
| Dropping a GameObject with no matching component on an `InterfaceReference` | The drawer shows a warning and keeps the old value. |

## Performance and lifetime

- `TryGetComponent<T>` and `GetComponent<T>` search the GameObject on every call. No timings were measured for this
  topic; cache the result where one collider is hit repeatedly.
- `HealthBehaviour.Update` does a null check and, only when regeneration is set, one `Tick`. No allocation per frame in
  that path by reading the code (not profiled).
- `DamageInfo` is a class: one small allocation per hit. That is fine for a few hits per second; if a profiler shows
  it, pool or reuse the object. A struct would avoid it but this section prefers classes unless justified.
- `Health` events are normal C# events: a subscriber that outlives its subject keeps the subject alive and one that
  is destroyed first leaves a dead handler on the list. Unsubscribe in `OnDisable` (as `HealthWatcher` does).
- `InterfaceReference<T>.Value` is a type test for a component assignment, and a component search each call when a
  GameObject was stored. The drawer stores the component, so use it.
- The drawer runs only in the Editor assembly and is never in a player build.
- The drawer is a UI Toolkit drawer (`CreatePropertyGUI`). A custom Editor that draws the Inspector with IMGUI will
  not use it [verify].
- Nothing here uses threads, `async` or coroutines.

## Try it

About ten minutes.

1. Build the scene from **Set up**. Select `Player` and look at **Health Watcher**: the **Health** field should show
   an object field. If the `InterfaceReference` does not show as one field at all, or Unity logs a serialization
   message, the generic serialization assumption above [verify] is wrong; report it in an issue.
2. Drag the `Crate` GameObject (not a component) onto **Health Watcher > Health**. Expected: the field shows the
   `HealthBehaviour` of the crate, not the GameObject. Drag the `Main Camera` onto it. Expected: a warning
   "Main Camera does not implement IHealth" and the old value stays.
3. Put the `Player` back into the field. Press **Play**.
4. Expected: the crate projectile (20 damage) destroys the crate; the player projectile (10 damage, 10 health) kills the
   player: the Console shows `Player saw a death caused by Physical damage.` and the player stays in the scene because
   **Destroy On Death** is off. The enemy projectile does 31, minus 2 armor, leaving 1 health: the enemy survives.
5. Stop. Duplicate the enemy projectile, set its position to `(3, 1, -2)` and **Amount** `31`, and press **Play**. Both
   fly the same line; the first leaves the enemy at 1 health and the second kills it, so the enemy is destroyed.
6. Stop. Select the enemy and set its `FlatArmor` **Reduction** to `40`. Press **Play**. Expected: the enemy survives
   every hit, because armor reduces each hit to zero and `Health` ignores zero damage.
7. Write the two tests from the **Why** section. Expected: both pass, and neither needs Play Mode.

Stretch: write `Crate : MonoBehaviour, IDamageable` that breaks after 3 hits and swap it in without editing
`DamageOnTouch`.

## With Pretzel

[Pretzel](https://github.com/Uee03/Pretzel) uses the same rule: interfaces only at substitution boundaries, for example
`ICameraShaker` in the camera package, with plain C# classes taking time as a parameter. There is no Pretzel package page
for this topic. These scripts are standalone and do not reference Pretzel.

## Sources

E-books (see [SOURCES.md](../../SOURCES.md)); explained in my own words, nothing copied:

- *Level up your code with design patterns and SOLID* (Unity): interface segregation, dependency inversion,
  interface vs abstract class.
- *C# Code Style Guide (Unity 6 edition)* (Unity): `I` + capability naming, thin MonoBehaviours, small classes.
- *Create modular game architecture with ScriptableObjects* (Unity 6 edition): delegate and strategy objects, event
  channels.
- *Create a hit system in Unity: collision detection and visual feedback* (Brian David, Medium): used as the "before".

Unity 6000.0 documentation checked for this page:

- [SerializeReference](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/SerializeReference.html)
- [Serialization rules](https://docs.unity.com/en-us/engine/6000.0/manual/programming-environment/code-reload-serialization/script-serialization/rules)
- [Component.TryGetComponent](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/Component.TryGetComponent.html),
  [GameObject.TryGetComponent](https://docs.unity.com/en-us/engine/6000.0/script-reference/unityengine/gameobject/trygetcomponent)
  and [Component.GetComponent](https://docs.unity.com/en-us/engine/6000.0/script-reference/unityengine/component/getcomponent)
- [Collision.collider](https://docs.unity.com/en-us/engine/6000.0/script-reference/unityengine/collision/collider)
  and [Collider.attachedRigidbody](https://docs.unity.com/en-us/engine/6000.0/script-reference/unityengine/collider/attachedrigidbody)
- [Component.CompareTag](https://docs.unity.com/en-us/engine/6000.0/script-reference/unityengine/component/comparetag)
  and [LayerMask](https://docs.unity.com/en-us/engine/6000.0/script-reference/unityengine/layermask)
- [C# compiler and language version](https://docs.unity3d.com/6000.0/Documentation/Manual/csharp-compiler.html)
- [Time.timeAsDouble](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/Time-timeAsDouble.html)
- [CustomPropertyDrawer](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/CustomPropertyDrawer.html),
  [PropertyDrawer.fieldInfo](https://docs.unity.com/en-us/engine/6000.0/script-reference/unityeditor/propertydrawer/fieldinfo),
  [ObjectField](https://docs.unity.com/en-us/engine/6000.0/script-reference/unityeditor/uielements/objectfield),
  [HelpBox](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/UIElements.HelpBox.html),
  [TrackPropertyValue](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/UIElements.BindingExtensions.TrackPropertyValue.html)

Not checked against the 6000.0 docs and marked `[verify]` above: interface support wording for `GetComponent`,
`CompareTag` allocation claims, generic serialization of `InterfaceReference<T>`, a `[SerializeReference]` type
picker, the drawer applying to generic subclasses through `useForChildren`, explicit members in UnityEvent lists, default
interface method runtime support, IMGUI custom editors, the Test Runner menu names, and whether dropping a GameObject
on an `ObjectField` whose `objectType` is `UnityEngine.Object` delivers the GameObject to the change callback.

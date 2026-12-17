# Serializable classes vs MonoBehaviours

Decide what is a component, an asset, a serialized value or plain C#, and keep Unity's serializer out of your rules.

> Status: compiles on Unity 6000.6.12f1 (batch mode) and the plain C# logic passed a 103-check smoke test there; not yet played in the Editor, not yet compiled on 6000.0. Targets Unity 6000.0 and newer. Packages: none.

Level: intermediate. Namespace and assembly: `Code101.Serialization` (runtime) and `Code101.Serialization.Editor`.

## What you get

| Script | What it does |
|--------|--------------|
| `Runtime/CharacterStats.cs` | Plain C# model: health, armor, damage, heal, speed. No scene, no Unity types. |
| `Runtime/CharacterSettings.cs` | `[Serializable]` settings class with two nested groups, using `[Header]`, `[Tooltip]`, `[Range]`, `[Min]`. Builds a `CharacterStats`. |
| `Runtime/CharacterBehaviour.cs` | The thin MonoBehaviour adapter. Owns a `CharacterSettings`, builds the stats in `Awake`, forwards calls. |
| `Runtime/SerializableDictionary.cs` | Dictionary stored as two lists through `ISerializationCallbackReceiver`. Repeated or null keys are rejected and reported, not thrown. |
| `Runtime/SerializableDictionaryDemo.cs` | Puts the dictionary in the Inspector and runs a duplicate key check from the context menu. |
| `Runtime/IAbility.cs`, `DamageAbility.cs`, `HealAbility.cs` | An interface and two plain C# implementations. |
| `Runtime/AbilityLoadout.cs` | MonoBehaviour with a `[SerializeReference] List<IAbility>`. |
| `Runtime/FloatRange.cs` | A small `[Serializable]` struct (with the `// Value type:` reason), used by `DamageAbility`. |
| `Runtime/ItemRecord.cs`, `ItemRecordInventory.cs` | Side by side, version 1: items are `[Serializable]` data in one list. |
| `Runtime/ItemComponent.cs`, `ItemComponentInventory.cs` | Side by side, version 2: every item is its own MonoBehaviour on its own GameObject. |
| `Editor/AbilityLoadoutEditor.cs` | UI Toolkit inspector with an **Add Ability...** menu built from `TypeCache.GetTypesDerivedFrom`. |
| `Editor/SerializationDemoSceneBuilder.cs` | Menu **Code101 > Demo Scenes > Serializable vs MonoBehaviour**: builds the demo scene by code (see Demo scene). |
| `Runtime/SerializationDemoPanel.cs` | Small IMGUI overlay for the demo scene: instructions and the Damage, Heal and other buttons. |
| `Runtime/Code101.Serialization.asmdef`, `Editor/Code101.Serialization.Editor.asmdef` | The two assemblies. The Editor one is Editor-only and references the runtime one. |

## Why

Unity does not save your C# objects the way a .NET serializer would. It has its own serializer that walks the
**fields** of a script and writes them into scenes, prefabs and assets. That serializer is fast and it drives the
Inspector, prefab overrides, `Instantiate` and hot reload, but it has hard rules: it sees fields, not properties, it
cannot store a dictionary, it ignores an interface-typed field, and it stores a nested class by value, so a derived
class is cut back to the declared type and a `null` comes back as a default object. Everything in this topic follows
from those rules.

The practical question is "what kind of thing is this?". A MonoBehaviour is a component: it needs a GameObject,
gets lifecycle messages and exists in a scene. A ScriptableObject is an asset: one shared object with an identity.
A `[Serializable]` class is only data that lives inside its owner and is copied into the owner's serialized text.
A plain C# class is not serialized at all and holds rules. The cheapest thing that does the job wins, and rules
stay in plain C# so they can be read and tested without a scene (the design-patterns e-book recommends this split;
see Sources).

Trade-offs: a MonoBehaviour per item is the most flexible (transform, physics, events) and the heaviest in the
Hierarchy and in scene text. A `[Serializable]` class in a list is light, but it has no identity, cannot be
referenced from another object, and is repeated by value wherever you use it. `[SerializeReference]` buys
polymorphism and `null`, and costs storage and load time, so Unity's own docs say to use it only where needed.

## Install

1. Copy the whole `Scripts` folder of this topic into your project, for example to `Assets/Code101/Serialization/`.
   It must keep the `Runtime` and `Editor` sub folders and both `.asmdef` files.
2. Wait for the compile. There are no packages to install. Editor code is only in the Editor assembly, so player
   builds are not affected.

## Set up

### A. Thin adapter and grouped settings

1. Create an empty GameObject named `Hero` and add the **Character Behaviour** component.
2. Expand **Settings**. You see two groups, **Health** (Max Health 100, Armor 0.1) and **Movement** (Walk Speed 4,
   Sprint Multiplier 1.5). Hover a field to read its tooltip.
3. Press Play, right-click the component header and choose **Debug > Apply Debug Damage**. The Console shows the
   amount that was really removed and the new health.

### B. Dictionary

1. Add **Serializable Dictionary Demo** to any GameObject.
2. Expand **Scores**. You see `Keys` and `Values` lists. Add two elements: key `a` value `1`, key `b` value `2`.
3. Add a third element and give it the key `a` again. The Console warns that an entry has a null or repeated key.
4. Right-click the component header, choose **Run Duplicate Key Check**. The Console logs `Duplicate key check: PASS`.

### C. SerializeReference abilities

1. On `Hero`, add **Ability Loadout** and drag `Hero` into its **Target** field.
2. Click **Add Ability...** and choose **Damage Ability**. Click again and choose **Heal Ability**.
3. Expand the elements and edit their fields. Each element is a different class, and Unity keeps that.
4. Press Play, right-click **Ability Loadout** and choose **Use All On Target**.

### D. Component per item vs record per item

1. Create `Backpack A`, add **Item Record Inventory**, and add three elements to **Items**.
2. Create `Backpack B` with three child GameObjects, each with **Item Component**. On `Backpack B` add
   **Item Component Inventory** and choose **Collect Child Items** from its context menu.
3. Run **Log Total Value** on both. Compare the Hierarchy and how the two look in the Inspector.

## Use it

Rules in plain C#, adapter in the scene:

```csharp
CharacterStats stats = settings.CreateStats();
float dealt = stats.TakeDamage(20f);   // armor applied inside the model, no scene needed
```

The adapter keeps no rules of its own:

```csharp
private void Awake()
{
    _stats = _settings.CreateStats();
}
```

Using the dictionary from game code (change it through methods, read it through `Items`):

```csharp
_scores.Set("a", 10);
if (_scores.TryGetValue("a", out int value)) { /* use value */ }
if (_scores.HasRejectedKeys) { /* a repeated or null key was typed in the Inspector */ }
```

A struct needs a reason, and a class is the default:

```csharp
// Value type: two floats with no identity, never null, copied on assignment like Vector2.
[Serializable]
public struct FloatRange { /* ... */ }
```

## What Unity serializes

| Case | Result |
|------|--------|
| `public` field, or `[SerializeField]` field, of a supported type | Serialized. |
| `static`, `const`, `readonly` field | Never serialized. |
| Property | Not serialized. A property with your own `[SerializeField]` backing field is serialized through that field. An auto property is only kept across hot reload; `[field: NonSerialized]` stops that. |
| Primitive, `string`, enum (32 bits or smaller), Unity types such as `Vector3`, `Color`, `AnimationCurve` | Serialized. |
| `UnityEngine.Object` reference (component, ScriptableObject, asset) | Serialized as a reference to that object. |
| Custom class or struct with `[Serializable]` | Serialized by value, inline, inside its owner. |
| Array or `List<T>` of a supported type | Serialized. Nested containers (list of lists, arrays of arrays) are not. |
| `Dictionary<K,V>`, `HashSet<T>` | Not serialized. Use serialization callbacks. |
| Interface or abstract typed field | Not serialized unless it has `[SerializeReference]`. |
| Derived class in a base-typed field | Cut back to the base type unless it has `[SerializeReference]`. |
| `null` class field | Comes back as an object with default fields, because by-value storage cannot hold `null`. |
| Deep nesting | Keep it shallow. Older manuals state a numeric depth limit; I did not find the number on the 6000.0 pages I read, so I do not state one [verify]. |

The Unity manual also advises keeping the serialized set small and flat, and never serializing duplicate or cached
data, because every stored field is a future compatibility problem. The thin-adapter rule follows: store the settings
and choices, compute the rest.

## Which kind of thing is it?

| Question | MonoBehaviour | ScriptableObject | `[Serializable]` class | Plain C# class |
|----------|---------------|------------------|------------------------|----------------|
| Needs scene presence or lifecycle messages (`Awake`, `Update`)? | Yes | No | No | No |
| Has its own identity (can be referenced from other objects)? | Yes, through the GameObject | Yes, it is an asset | No, it lives inside its owner | No |
| Shared by many users without copies? | One per object | Yes, one asset | No, every owner stores a copy | Only through code references |
| Saved with the scene, prefab or asset? | Yes, in the scene or prefab | Yes, as an asset file | Yes, inside the owner's data | No |
| Good for | Adapters to the scene: input, physics, rendering | Shared config, event channels, runtime sets | Grouped settings, small value-like data, list entries | Rules, math, state machines, anything testable |

Notes:

- A ScriptableObject changed in a built player is not a save file: the change is lost when the session ends (it
  persists only when edited in the Editor). Use a save system for player progress. The ScriptableObjects e-book
  says the same, see Sources.
- "Saved" for a plain C# class means you wrote it out yourself, for example with `JsonUtility`.

## The thin-adapter rule

A MonoBehaviour is an adapter between Unity and your game. It reads Inspector values, owns the lifecycle, and calls
into plain C# that takes its inputs as parameters. `CharacterBehaviour` has three jobs only: hold
`CharacterSettings`, build `CharacterStats` in `Awake`, forward calls. Damage, armor and speed rules live in
`CharacterStats`, which you can call from a plain test or from another adapter. The same split is why
`IAbility.Activate` takes the random `roll` as a parameter instead of calling `Random` itself.

## Serialized field names are keys

Unity stores a field by its **name**. Scenes, prefabs, assets and your own `JsonUtility` saves all use that name as
the key. Rename `_maxHealth` to `_hitPoints` and every stored value is silently lost: the new field gets its
default. This section's code never uses `[FormerlySerializedAs]` (the Code101 and Pretzel rule): rename the field in
the same change as the data that holds it, or migrate the data on purpose. The same applies to a type name stored by
`[SerializeReference]`, see below.

## Class or struct

| Point | Class | Struct |
|-------|-------|--------|
| Copy on assignment | Copies a reference | Copies all fields |
| Passing and returning | Cheap, one reference | Copy cost grows with size; keep it to a few fields |
| Boxing | None | Boxed when treated as `object` or as an interface it implements, which allocates |
| Mutation | Shared, everyone sees it | Easy to change a copy by accident |
| Default | Yes | Only for value semantics |

Typical mistake: `list[0].Min = 5f` does not compile for a struct in a `List<T>`, because the indexer returns a copy.
You have to read it, change it and write it back. Use a struct only when the thing really behaves like a value: no
identity, never meaningfully `null`, small, such as a range or a point. Then write the reason on the line above,
`// Value type: <reason>`, as in `FloatRange`. A serialized struct cannot have `readonly` fields because Unity writes
them, so it is mutable by construction. For the allocation side, the console and PC performance e-book lists
boxing as one of the common sources of garbage; measure in a player build before changing a design for it.

## `[SerializeReference]` for polymorphic plain C# lists

Use it when a field of an interface, abstract class or base class must hold **different concrete classes**, or when
it must hold `null`, or when two fields must point at the **same** object. `AbilityLoadout` uses it for
`List<IAbility>`. On a list, the attribute applies to the elements.

Rules from the Unity docs:

- Elements must be instances of a `[Serializable]` class (not a struct) and not derive from `UnityEngine.Object`.
- Dictionaries and other unsupported types are not allowed as values.
- Each element is stored with its **fully qualified class name** plus its data, in a separate `references` section of
  the owner's serialized text.
- If the class no longer exists when loading, the element becomes `null` but the stored data is kept; the editor API
  `SerializationUtility.HasManagedReferencesWithMissingTypes` detects it.
- Shared references work only inside one owner. Two different components that hold the same object get two copies.
  Share across objects with a ScriptableObject instead.
- It costs more storage, memory and load time than by-value serialization, so use plain `[Serializable]` where you
  do not need the features above.

Rename and refactor risk: because the class name (and namespace and assembly) is stored, renaming, moving or
deleting `DamageAbility` breaks every stored element that used it. Plan the change like a data migration. There is an
attribute meant for moved types, `MovedFrom`, which I have not verified for this case [verify]; do not rely on it
until you have tried it.

Inspector support in Unity 6: I could not confirm in the 6000.0 docs that the default Inspector offers a built-in type
picker for a `[SerializeReference]` list [verify]. This topic's editor script avoids the question: it adds entries
itself and lets the default Inspector draw the fields. `AbilityLoadoutEditor` does four things: it finds types with
`TypeCache.GetTypesDerivedFrom<IAbility>()` (a documented API; it returns an unordered collection, so the script
sorts the names), keeps only concrete, serializable, non-struct, non-`UnityEngine.Object` types with a public
parameterless constructor, opens a `GenericMenu`, and assigns a new instance to `SerializedProperty.managedReferenceValue`
before `ApplyModifiedProperties`, which also records Undo. The field name `_abilities` appears once in the editor as a
string, so renaming the field means changing that string too. The menu position (`GenericMenu.DropDown` is documented as
taking a screen rect, and the script passes the button's `worldBound`) is unconfirmed [verify]; if it opens in the wrong
place use `menu.ShowAsContext()` instead.

## Dictionaries with `ISerializationCallbackReceiver`

Unity cannot store a dictionary, so `SerializableDictionary<TKey, TValue>` stores two lists that Unity can store and
rebuilds the dictionary in `OnAfterDeserialize`. `OnBeforeSerialize` writes the dictionary back into the lists. Keys
must be types Unity can serialize, and the order in the lists is not guaranteed to match insertion order.

The Inspector can type two equal keys, and `Dictionary.Add` would throw. This implementation keeps the first entry
for a key, skips null keys, and lists the skipped keys in `RejectedKeys`. While any key is rejected, it does not
overwrite the lists, so the duplicate stays visible and the author can fix it. Runtime changes made during that time are
not written back, which is why the demo warns in `OnValidate`.

The callbacks can run on a different thread from most of Unity's API (Unity's docs warn about this), so the code
touches only its own fields and calls no Unity API.

## Constructors and `new()` pitfalls

- Unity creates serializable objects itself. A constructor with parameters, like `ItemRecord(string, float, int)`,
  is **never** called for data loaded from a scene, prefab or asset. Values come from the serialized text.
- Field initializers (`= 100f`) still run when Unity creates the object, and then the stored values overwrite them.
  Changing the default in code later therefore does **not** change objects that were already saved; only new
  objects get the new default.
- Unity's docs say constructors and field initializers of serializable types run on a loading thread, so never call
  Unity API from them (math, `Vector3` and `Debug.Log` are safe). Build things that need the engine in `Awake`, as
  `CharacterBehaviour` does with `CreateStats()`.
- Give a serializable class a public parameterless constructor if you also add a parameterised one, as `ItemRecord` does. Whether Unity
  can load a class that has no parameterless constructor is not covered in the pages I read [verify].
- `new()` on a `[SerializeReference]` field only sets a default; the stored value still wins once saved.

## JsonUtility and other JSON

`JsonUtility` uses the same rules as the Inspector: fields only, supported types only, no dictionaries, and the
top level must be an object, not an array or a bare `List<T>` (wrap the list in a class). It is small and fast to set
up. When you need dictionaries, polymorphism or properties in JSON, the usual answer is a different library such as
Newtonsoft Json.NET, which Unity offers as a package. This topic does not use one. The saving topic goes further.

## Side by side: per-item MonoBehaviour vs a serializable class

| Point | `ItemComponent` per item | `ItemRecord` in a list |
|-------|--------------------------|------------------------|
| Objects in the scene | One GameObject, Transform and component per item | None extra; the data is inside the owner |
| Scene or prefab text | Each item has its own entries | One list inside the owner's entry |
| Inspector | Many objects to select; each item is edited on its own object | One list in one place |
| Lifecycle and messages | Yes (`Awake`, `OnEnable`, physics events) | None |
| Own transform, collider, references from outside | Yes | No |
| Reference from another object | Yes, the component | No (copy it, or index it) |
| Per-item overhead | Higher: GameObject plus Transform plus component | Lower: the fields only |
| Best for | Things that exist in the world | Data rows, settings, entries in a table |

These are qualitative differences only. No sizes or timings were measured for this page. If the difference matters for
your game, measure it in a player build with the Profiler and Memory Profiler.

## Rules and numbers

| Value | Default | Why |
|-------|---------|-----|
| Max Health | 100 (minimum 1) | Round number for the exercise. |
| Armor | 0.1, range 0 to 0.9 | A fraction of damage ignored. 0.9 is the cap so damage never reaches zero. |
| Walk Speed | 4 units per second | Readable value for a small test scene. |
| Sprint Multiplier | 1.5, range 1 to 3 | Walk speed times this while sprinting. |
| Debug Amount | 10 | Context menu damage and heal. |
| Damage Ability | 5 to 10 | `Lerp(roll)` of a `FloatRange`. |
| Heal Ability | 15 | Fixed amount, cut at max health. |
| Item Record / Component | weight 1, value 1 | Smallest meaningful row. |
| Callback work in `ISerializationCallbackReceiver` | Own fields only | May run off the main thread. |

## Demo scene

Menu: **Code101 > Demo Scenes > Serializable vs MonoBehaviour**. It builds and opens
`Assets/Code101/Serialization/Demo/SerializationDemo.unity` (code: `Editor/SerializationDemoSceneBuilder.cs`; it
needs no extra assets and adds nothing to Build Settings). The scene was generated by code and has not been
played yet `[verify]`.

| GameObject | Components | Pre-filled by the builder |
|------------|------------|---------------------------|
| `Main Camera` | Camera (orthographic, size 5, dark background) | |
| `Hero (CharacterBehaviour)` | Character Behaviour | Default settings. |
| `Ability Loadout (AbilityLoadout)` | Ability Loadout | A Damage Ability and a Heal Ability in the `[SerializeReference]` list; Target is `Hero`. |
| `Serializable Dictionary Demo` | Serializable Dictionary Demo | Scores: alice 120, bob 95, cara 140. |
| `Backpack A (ItemRecordInventory)` | Item Record Inventory | Three records: potion, sword, shield. No child objects. |
| `Backpack B (ItemComponentInventory)` | Item Component Inventory | Three child GameObjects, each with an Item Component (same data), listed in Items. |
| `Demo Panel (SerializationDemoPanel)` | Serialization Demo Panel (IMGUI overlay) | Instructions and references to all of the above. |

In Play mode:

1. Select each object and compare its Inspector: grouped **Settings** on `Hero`, the two entries in the **Abilities**
   list, the **Keys** and **Values** lists, and `Backpack A` (rows inside one component) against `Backpack B`
   (three child objects).
2. Click **Damage** in the panel. With Armor 0.1 and an amount of 10, health should go from 100 to 91.
3. Click **Heal** to add up to 10 back, capped at 100. Click **Use all abilities**: the Damage Ability removes 5 to 10
   (before armor) and the Heal Ability adds up to 15; the panel shows the summed effect and new health.
4. Click **Print dictionary**: the Console lists alice, bob and cara with their values.
5. Read the two item lines in the panel: Records reports three items in one component and no item GameObjects;
   Components reports three Item Components on three GameObjects. Both totals are 225.

Expected result: the same item data is stored two ways, and only the component version adds GameObjects to the
Hierarchy. Delete the demo folder to remove the scene.

## Common mistakes

| Mistake | What happens | Fix |
|---------|--------------|-----|
| Renaming a serialized field | Stored data is silently lost; the field gets its default | Rename the field and migrate the data in the same change. Never rely on a different name. |
| Forgetting `[Serializable]` on a nested class or struct | The field does not show in the Inspector and is not saved | Add the attribute to the type (non-static). |
| Expecting inheritance to serialize | Only the base class fields are stored; the derived instance is rebuilt as the base type | Use `[SerializeReference]`, or avoid inheritance in data. |
| Using a property as the stored value | Nothing is saved | Serialize a field and expose a read-only property. |
| Expecting a `Dictionary` or `HashSet` to appear | It does not serialize | Use `SerializableDictionary` or two lists. |
| Declaring a field as an interface and expecting an Inspector slot | No slot, nothing saved | Use `[SerializeReference]` with plain classes, or a concrete `MonoBehaviour`/`ScriptableObject` reference. |
| Expecting `null` for a plain class field | You get a default object | Use `[SerializeReference]`, or test a flag such as `HasValue`. |
| Relying on constructor parameters | Not called for loaded data | Initialise in `Awake` or `OnAfterDeserialize`. |
| Changing a default in code and expecting old objects to follow | They keep the saved value | Treat defaults as data: migrate or reset the values on purpose. |
| Using `list[i].Field = x` on a struct | Compile error, or you edit a copy | Read, change, write back, or use a class. |
| Making every record a MonoBehaviour | A GameObject per row in the scene | Use a `[Serializable]` class unless it needs scene presence. |
| Renaming a `[SerializeReference]` class | Elements load as `null`, data stays in the file | Plan it as a migration, check `HasManagedReferencesWithMissingTypes`. |
| Mutating a ScriptableObject at runtime and calling it a save | Lost when the player closes | Save through a real save system. |

## Performance and lifetime

- Serialization by value is cheaper than `[SerializeReference]` in storage, memory and load time (Unity docs).
- Constructors and callbacks may run on a loading thread: keep them cheap and engine-free.
- `OnBeforeSerialize` in `SerializableDictionary` clears and refills two lists; it allocates only when the lists
  grow. It runs whenever Unity serializes the object (for example in the Editor), not once per frame.
- `AbilityLoadout.UseAll` is a plain `for` loop with no LINQ and no allocation of its own.
- `ItemComponentInventory.CollectChildItems` is a context-menu action that fills an existing list, not per-frame code.
- No claims about speed or memory differences between the two inventory styles are made without a measurement.
- Nothing here needs disposal or cancellation. `CharacterStats.HealthChanged` is a plain C# event: if you subscribe
  from a MonoBehaviour, unsubscribe in `OnDisable`.

## Try it (5 to 10 minutes)

1. Do setup A. Press Play and run **Apply Debug Damage** once. Expected: damage is 9 (10 reduced by 10 percent
   armor) and health is 91 out of 100.
2. Stop Play. In `CharacterSettings.cs` rename `_walkSpeed` to `_speed` (and the property reference). Look at the
   component: **Walk Speed** is back at 4 whatever you had typed. Revert the rename. That is the "field names are keys"
   rule.
3. Do setup C with only **Damage Ability**, press Play and run **Use All On Target** a few times. Expected: each call
   removes 4.5 to 9 health (5 to 10 reduced by armor) and the log shows the new health.
4. Add **Heal Ability**, run it again. Expected: the heal brings health back up, never above 100.
5. Do setup B. Expected: a warning for the repeated key and **Duplicate key check: PASS**.
6. Do setup D. Expected: both inventories report a total value of 3 with default items. Note what the Hierarchy and
   Inspector look like for each.

## With Pretzel

Pretzel is the style reference (explicit types, `[SerializeField]` private fields, thin adapters) and does not
depend on this page. There is no Pretzel package page for this topic; the saving topic points to its `data`
package, which keeps save data in plain `[Serializable]` classes. See [Uee03/Pretzel](https://github.com/Uee03/Pretzel).

## Sources

- Unity e-book, *Level up your code with design patterns and SOLID*: serializing interfaces, plain classes owned by a
  component, splitting responsibilities.
- Unity e-book, *Create modular game architecture with ScriptableObjects* (Unity 6 edition): serialization primer, component vs
  ScriptableObject, SO data is not a save file.
- Unity e-book, *C# Code Style Guide (Unity 6 edition)*: `[SerializeField]`, `[Tooltip]`, `[Range]`, grouped `[Serializable]` classes.
- Unity e-book, *Optimize your game performance for consoles and PCs (Unity 6 edition)*: boxing and allocation as a source of
  garbage.
- Unity 6000.0 manual: Serialization rules, Custom serialization, Serialization best practices (docs.unity.com, Unity Engine 6000.0).
- Unity 6000.0 script reference: `SerializeReference`, `ISerializationCallbackReceiver`, `JsonUtility`, `TypeCache.GetTypesDerivedFrom`,
  `InspectorElement.FillDefaultInspector`, `GenericMenu.DropDown`.
- See [SOURCES.md](../../SOURCES.md) for the full list.

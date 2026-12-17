# Style and layout for the Unity section

Follows the Pretzel code style ([Uee03/Pretzel](https://github.com/Uee03/Pretzel): `.editorconfig`,
`pretzel-code-standards`, `unity-csharp.instructions`), adapted so nothing here depends on Pretzel.

## Folder layout

```text
unity/
  README.md  SOURCES.md  STYLE.md
  01-foundations/
    README.md                     wave index
    NN-topic-slug/
      README.md                   the page
      Scripts/
        Runtime/                  copy into Assets/Code101/<Topic>/
          Code101.<Topic>.asmdef
          *.cs
        Editor/                   only when the topic has Editor code
          Code101.<Topic>.Editor.asmdef
          *.cs
```

- Each topic is **self-contained**: copy one `Scripts` folder and it compiles. Never reference another topic's assembly;
  duplicate a tiny type instead.
- Namespace = `Code101.<Topic>` (block-scoped), assembly = the same name, e.g. `Code101.Coroutines`.
  Do **not** put `Unity` in a namespace name (it would hide `Unity.Cinemachine`, `Unity.InputSystem`).
  Topic names: ProjectSetup, ScriptableObjects, Interfaces, Serialization, Coroutines, Tweening, Saving, Inputs.
- Editor code only in the `Editor` asmdef (`includePlatforms: ["Editor"]`) and never referenced by Runtime.
- Unity 6000.0 minimum. A newer-only API needs a version define (`UNITY_6000_2_OR_NEWER`) and must still compile on 6000.0.

## C# rules (checked with the Pretzel `Test-CodeStandards.ps1` line checks)

- Explicit types, never `var`. `List<Enemy> enemies = new();` is fine.
- Braces on every `if`/`else`/`for`/`foreach`/`while`/`using`/`lock`, including one statement.
- Block-scoped namespaces (Unity C# 9: no file-scoped). `using` directives outside the namespace, `System` first.
- Private and static fields `_camelCase`; public fields `PascalCase`; constants `PascalCase`. Never `m_`, `s_`, `k_`,
  `UPPER_CASE`. Prefer `[SerializeField] private float _speed;` with a read-only `Speed` property.
- Strings: `string.Equals(a, b, StringComparison.Ordinal)`, never `==`/`!=`, never `ToLower`/`ToUpper` to compare;
  `StartsWith`/`EndsWith`/`Contains`/`IndexOf` take a `StringComparison`; string-keyed `Dictionary`/`HashSet` take a
  `StringComparer`. Ordinal for ids, paths, tokens; `OrdinalIgnoreCase` for text a person types.
- Public properties and methods expose `IReadOnlyList<T>` / `IReadOnlyDictionary<K,V>`; mutate through methods.
- Classes by default. A struct needs `// Value type: <reason>` on the line above it.
- One public top-level type per file, named after the file.
- Methods returning `Task`, `ValueTask`, `Awaitable` or `UniTask` end in `Async` (not Unity messages).
- `Debug.Log*`, never `Console.*`.
- No `[FormerlySerializedAs]`; serialized field names are asset and save keys.
- Comments only for non-obvious intent, one short line. XML `<summary>` on public types and members that form the API.
  No commented-out code, bylines or stale TODOs.
- Lines about 120 characters. One declaration per line. No redundant `= 0` / `= null` initializers.
- Member order: fields, properties, events, Unity messages, public methods, private methods.
- MonoBehaviours are thin adapters; rules live in plain C# classes that take time and input as parameters.
- Never call `GetComponent`, `Find*` or `Camera.main` per frame; no LINQ or string formatting in per-frame code.
- Do not block on `.Result`/`.Wait()`, no `async void` outside event boundaries, no unobserved fire-and-forget; pass a
  `CancellationToken` (use `destroyCancellationToken` in MonoBehaviours).
- Unity 6 APIs: `Rigidbody(2D).linearVelocity`/`linearDamping`, `FindFirstObjectByType`/`FindAnyObjectByType`,
  `PhysicsMaterial`/`PhysicsMaterial2D`, `Awaitable`, Input System package, Cinemachine 3 (`Unity.Cinemachine`).

## Page template (README.md of a topic)

1. Title and one-line purpose.
2. Status box: `> Status: not yet run in Unity. Unity 6000.0 and newer. Packages: <list or none>.`
3. **What you get**: table of the scripts and what each does.
4. **Why**: the problem in two or three short paragraphs, with the trade-offs.
5. **Install**: copy steps and any package install (exact Package Manager names).
6. **Set up**: numbered steps, every click and field value named.
7. **Use it**: short code snippets showing how game code uses the scripts.
8. **Rules and numbers**: a table of the defaults and why.
9. **Common mistakes**: what goes wrong and the fix.
10. **Performance and lifetime**: allocation, cancellation, disposal claims, each only if true.
11. **Try it**: a 5 to 10 minute exercise with the expected result.
12. **With Pretzel**: link to the matching package page, and what differs.
13. **Sources**: e-book titles and docs links (see SOURCES.md). Never copy book text or code.

Mark anything not confirmed in the version-matched Unity docs with `[verify]` in the draft and resolve it before
finishing; if it cannot be resolved, state the uncertainty in the page.

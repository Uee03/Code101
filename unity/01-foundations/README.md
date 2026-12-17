# Wave 1: Foundations

Eight topics that every other wave builds on. Status: compiled and logic-tested on Unity 6000.6.12f1, not yet played by
a person (see [../README.md](../README.md)).

| # | Topic | Level | What you get |
|---|-------|-------|--------------|
| 01 | [Project settings](01-project-settings/README.md) | Beginner | Settings checklist, folder and `.gitignore`/`.gitattributes` templates, Editor folder-setup menu |
| 02 | [ScriptableObjects](02-scriptable-objects/README.md) | Intermediate | Data definitions, event channels, runtime sets, runtime-state reset |
| 03 | [Interfaces](03-interfaces/README.md) | Intermediate | Substitution boundaries, `IDamageable`, interface references in the Inspector |
| 04 | [Serializable classes vs MonoBehaviours](04-serializable-vs-monobehaviour/README.md) | Intermediate | Plain C# models with thin adapters, `[Serializable]` settings, `[SerializeReference]` |
| 05 | [Coroutines](05-coroutines/README.md) | Beginner | Correct lifetime, restartable routines, cached waits, coroutine vs `Awaitable` |
| 06 | [Tweening without a library](06-tweening/README.md) | Intermediate | Easing, frame-rate independent smoothing, `Awaitable` tweens |
| 07 | [Saving data](07-saving-data/README.md) | Advanced | Result-based load, schema versions and migrations, atomic writes, backups, slots, autosave |
| 08 | [Input System](08-input-system/README.md) | Intermediate | Code-built actions, input buffer, contexts, rebinding and saved overrides |

Suggested order for a new project: 01, 08, 05, 06, 03, 04, 02, 07.

## Demo scenes

Every topic has a menu item that builds a ready-to-play demo scene by code (nothing to import by hand). Copy the topic's
`Scripts` folder into `Assets/Code101/<Topic>/` (the page says which name), then choose the menu item and press Play.
The scene opens with an on-screen panel (IMGUI) that lists what to do.

| Topic | Menu item | Scene |
|-------|-----------|-------|
| 01 | Code101 > Demo Scenes > Project Settings | `Assets/Code101/ProjectSetup/Demo/ProjectSetupDemo.unity` |
| 02 | Code101 > Demo Scenes > Scriptable Objects | `Assets/Code101/ScriptableObjects/Demo/ScriptableObjectsDemo.unity` |
| 03 | Code101 > Demo Scenes > Interfaces | `Assets/Code101/Interfaces/Demo/InterfacesDemo.unity` |
| 04 | Code101 > Demo Scenes > Serializable vs MonoBehaviour | `Assets/Code101/Serialization/Demo/SerializationDemo.unity` |
| 05 | Code101 > Demo Scenes > Coroutines | `Assets/Code101/Coroutines/Demo/CoroutinesDemo.unity` |
| 06 | Code101 > Demo Scenes > Tweening | `Assets/Code101/Tweening/Demo/TweeningDemo.unity` |
| 07 | Code101 > Demo Scenes > Saving Data | `Assets/Code101/Saving/Demo/SavingDemo.unity` |
| 08 | Code101 > Demo Scenes > Input System | `Assets/Code101/Inputs/Demo/InputsDemo.unity` |

The scene builders were run in Unity 6000.6.12f1 batch mode and each scene was played for about 120 frames with its
buttons exercised through code (183 checks, no errors). A person has not clicked through them yet. The Input System
scene needs **Active Input Handling** set to *Input System Package (New)* or *Both*.

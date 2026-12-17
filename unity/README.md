# Unity guides and scripts

Plug-and-play guides for Unity 6 (6000.0 LTS and newer). Each topic is one page plus a `Scripts/` folder you copy into
your project. Pages explain the idea, why it matters, every setup step, the rules and the common mistakes. Scripts are
standalone: **no dependency on Pretzel or on any other topic here** (R3, UniTask, LitMotion and VContainer are only
used on their own pages, and only when you install them).

> **Status: compiled and logic-tested, not yet played in the Editor.** Pages and scripts were written from the official
> Unity documentation and the packages' own docs, checked against [STYLE.md](STYLE.md) with a static checker, compiled
> in Unity 6000.6.12f1 (batch mode), and the plain C# logic passed a smoke test there (103 checks for wave 1). Not yet
> done: compiling on 6000.0, and play-mode behaviour (tweens, coroutines, hit flash, Inspector drawers, interactive
> rebinding). If something does not compile or behave as written, open an issue with the Unity version and the Console
> message.

Tested, working Unity code lives in [Uee03/Pretzel](https://github.com/Uee03/Pretzel). Each page ends with a
"With Pretzel" box that points to the matching package. Sources and e-books: [SOURCES.md](SOURCES.md).

## How to use a topic

1. Read the page (`README.md` in the topic folder).
2. Copy the topic's `Scripts` folder into your project, for example to `Assets/Code101/<Topic>/`.
3. Follow the page's **Set up** steps, then **Try it**.

Free choice: read any topic in any order. A topic never needs another topic's code; where one topic builds on another
the page says so and shows the idea, not a dependency.

## Waves

| Wave | Topics | Status |
|------|--------|--------|
| [1. Foundations](01-foundations/README.md) | Project settings, ScriptableObjects, interfaces, serializable classes vs MonoBehaviours, coroutines, tweening without a library, saving data, Input System | written, compiled, logic smoke-tested |
| 2. Controllers | 2D platformer, top-down dungeon crawler, grid tactics, tower defense, isometric, 2.5D, 3D, collision detection | planned |
| 3. World and look | Tilemaps, lighting, animation, art setup, Cinemachine, audio | planned |
| 4. Graphics and UI | Shader Graph, VFX Graph, UI Toolkit UI, UI Toolkit editor scripts | planned |
| 5. Packages and netcode | R3, UniTask, LitMotion, VContainer, multiplayer | planned |

License: MIT, like the rest of Code101.

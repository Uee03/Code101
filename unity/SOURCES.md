# Unity section: sources

Official Unity e-books and guides the Unity pages are checked against. The PDFs are **not** stored in this
repository (they are Unity's copyright); the Unity pages cite them by title and chapter and explain everything in
their own words. Tested, working Unity code comes from [Uee03/Pretzel](https://github.com/Uee03/Pretzel), the source
of truth for what works. The scripts here do not depend on it.

## Unity e-books (Unity 6 unless noted)

| Topic | Source |
|-------|--------|
| ScriptableObjects (Unity 6) | [Create modular game architecture with ScriptableObjects](https://unity.com/resources/create-modular-game-architecture-scriptableobjects-unity-6) |
| ScriptableObjects (older edition) | [Create modular game architecture in Unity with ScriptableObjects](https://unity.com/resources/create-modular-game-architecture-with-scriptable-objects-ebook?isGated=false) |
| Editor productivity | [Tips to increase productivity in Unity 6](https://unity.com/resources/tips-improve-productivity-workflow-unity-6) |
| C# style | [C# Code Style Guide (Unity 6 edition)](https://unity.com/resources/c-sharp-style-guide-unity-6) |
| Multiplayer | [The Ultimate Advanced Multiplayer Networking Guide](https://unity.com/resources/ultimate-guide-advanced-multiplayer-networking) |
| Performance: mobile, XR, web | [Optimize performance for mobile, XR & web games (Unity 6 edition)](https://unity.com/resources/mobile-xr-web-game-performance-optimization-unity-6) |
| Performance: console, PC | [Optimize your game performance for consoles and PCs (Unity 6 edition)](https://unity.com/resources/console-pc-game-performance-optimization-unity-6) |
| Performance: mobile (2021) | [Optimize your game performance for mobile](https://unity.com/resources/unity-e-book-optimize-your-mobile-game-performance?isGated=false) |
| Project organization, version control | [Best practices for project organization and version control (Unity 6 edition)](https://unity.com/resources/best-practices-version-control-unity-6) |
| Game programming patterns | [Level up your code with game programming patterns](https://unity.com/resources/level-up-your-code-with-game-programming-patterns?isGated=false) |
| Design patterns and SOLID | [Level up your code with design patterns and SOLID](https://unity.com/resources/design-patterns-solid-ebook) |
| 2D art, animation, lighting | [How to make a 2D game: art, animation, and lighting for artists (Unity 6.3 LTS)](https://unity.com/resources/2d-game-art-animation-lighting-unity-6-3-lts) |
| UI Toolkit | [Create scalable and performant UI for games in Unity 6](https://unity.com/resources/scalable-performant-ui-uitoolkit-unity-6?isGated=false) |
| Shaders and VFX with URP | [Create shaders and visual effects with URP (Unity 6)](https://unity.com/resources/create-shaders-visual-effects-urp-unity-6) |
| Advanced VFX | [Unity 6: The definitive guide to advanced visual effects](https://unity.com/resources/creating-advanced-vfx-unity6) |
| URP | [Introduction to URP for advanced creators (Unity 6 edition)](https://unity.com/resources/introduction-to-urp-advanced-creators-unity-6) |
| Animation (2022 LTS) | [Definitive guide to animation with Unity 2022 LTS](https://unity.com/resources/definitive-guide-animation-unity-2022-lts-ebook?isGated=false) |

## Hub and packages

| Topic | Source |
|-------|--------|
| All Unity best-practice pages and e-books | [unity.com/how-to](https://unity.com/how-to) |
| Pretzel (tested Unity packages, style reference) | [Uee03/Pretzel](https://github.com/Uee03/Pretzel) |
| R3 | [Cysharp/R3](https://github.com/Cysharp/R3) |
| UniTask | [Cysharp/UniTask](https://github.com/Cysharp/UniTask) |
| LitMotion | [annulusgames/LitMotion](https://github.com/annulusgames/LitMotion) |
| VContainer | [VContainer docs](https://vcontainer.hadashikick.jp/) and [hadashiA/VContainer](https://github.com/hadashiA/VContainer) |

## Articles and manual pages

| Topic | Source |
|-------|--------|
| Tweening without a library | [The right way to Lerp in Unity](https://gamedevbeginner.com/the-right-way-to-lerp-in-unity-with-examples/#right_way_to_use_lerp) |
| 2D platformer feel | [How to make 2D platformer movement that feels good](https://medium.com/@ggstrider1/how-to-make-2d-platformer-movement-that-feels-good-fe69fbe18196) |
| Coroutines | [Leveling up your Unity coroutines](https://dzone.com/articles/leveling-up-your-unity-coroutines-advanced-pattern) |
| Execution order | [Event function execution order (6000.7)](https://docs.unity.com/en-us/engine/6000.7/manual/scripting/managing-update-order/execution-order) |
| Hit system | [Create a hit system in Unity: collision detection and visual feedback](https://medium.com/@Brian_David/create-a-hit-system-in-unity-collision-detection-visual-feedback-cd099dfb485a) |
| Collision modes (2022.3) | [Optimize Rigidbody collision detection modes](https://docs.unity3d.com/2022.3/Documentation/Manual/physics-optimization-cpu-rigidbody-collision-modes.html) |
| Collision modes (6000.0) | [Choose a collision detection mode](https://docs.unity.com/en-us/engine/6000.0/manual/physics-section/physics-overview/collision-section/collision-detection/choose-collision-detection-mode) |
| Saving data (tested code) | Pretzel `data` package and the SpaceInvaders example `SaveService` ([Uee03/Pretzel](https://github.com/Uee03/Pretzel)) |

## Rules for using the sources

- Never copy text or code from an e-book. Write the idea in your own words, check it against the version-matched
  Unity manual or package documentation, and cite the e-book by title and chapter.
- Official version-matched Unity and package documentation and installed source are authoritative; an e-book
  written for 2021 or 2022 is a starting point and is checked against Unity 6 before it is used.
- Keep the PDFs outside the repository (Pretzel keeps them in a git-ignored `.books/` folder).

# Project settings and project setup

Set a new Unity 6 project up once, properly: folders, version control, Editor and Player settings, physics, quality,
assembly definitions, presets and a profiling habit. Beginner level.

> Status: compiles on Unity 6000.6.12f1 (batch mode) and the plain C# logic passed a 103-check smoke test there; not yet played in the Editor, not yet compiled on 6000.0. Targets Unity 6000.0 and newer. Packages: none required. Optional: Input System
> (`com.unity.inputsystem`), Project Auditor (`com.unity.project-auditor`), Universal RP (already in the Universal 2D
> and Universal 3D templates).

## What you get

| File | What it does |
|------|--------------|
| `Templates/gitignore.txt` | A real `.gitignore` for Unity. Rename to `.gitignore` in the repository root. |
| `Templates/gitattributes.txt` | A real `.gitattributes`: line endings and Git LFS patterns. Rename to `.gitattributes`. |
| `Scripts/Runtime/Code101.ProjectSetup.asmdef` | Assembly definition for the runtime scripts (also the model for your own asmdef). |
| `Scripts/Runtime/StaticStateReset.cs` | Central list of "reset my statics" callbacks; runs at the start of every Play Mode session. |
| `Scripts/Runtime/ScoreCounter.cs` | Sample static class that registers a reset with `StaticStateReset`. |
| `Scripts/Runtime/ScoreCounterDemo.cs` | Sample MonoBehaviour that adds points once per session and logs the score. |
| `Scripts/Runtime/ProjectSetupDemoPanel.cs` | Small IMGUI overlay for the demo scene (title, instructions, status, buttons). |
| `Scripts/Runtime/ScoreCounterDemoControls.cs` | Wires `ScoreCounter` to the panel: add-point button and score status line. |
| `Scripts/Editor/Code101.ProjectSetup.Editor.asmdef` | Editor-only assembly definition (`includePlatforms: ["Editor"]`), references `Code101.ProjectSetup`. |
| `Scripts/Editor/ProjectSetupDemoSceneBuilder.cs` | Menu item **Code101 > Demo Scenes > Project Settings**: builds the demo scene by code. |
| `Scripts/Editor/ProjectFolderPlan.cs` | The list of folders to create. Edit it to match your team's layout. |
| `Scripts/Editor/ProjectFolderCreator.cs` | Creates missing folders, never overwrites, adds `.gitkeep` to empty ones. |
| `Scripts/Editor/ProjectFolderMenu.cs` | Menu item **Code101 > Project Setup > Create Folders**. |
| `Scripts/Editor/SettingsReportBuilder.cs` | Reads the key settings and formats them next to the checklist value. |
| `Scripts/Editor/SettingsReportMenu.cs` | Menu item **Code101 > Project Setup > Print Settings Report**. |

## Why

Most "my project is a mess" problems start in the first hour: no agreed folders, a `Library` folder in Git, `.meta`
files lost, a game that plays differently in the Editor and in a build because nobody looked at the color space, the
scripting backend or the quality tiers. None of it is hard, but all of it is painful to change later, because moving
files, switching color space or splitting scripts into assemblies touches everything. So decide early, write it down,
and keep the decisions in version control.

Two trade-offs matter more than the rest. First, **speed of iteration against accuracy of Play Mode**. Unity can skip
the Domain Reload and Scene Reload when you press Play, which makes Play Mode start much faster in a big project, but
static fields and static event subscribers then survive between sessions, so the game starts "dirty". Second,
**fewer tweaks against fewer surprises**: the Unity templates ship sensible defaults, and the best move for most
settings is to leave them alone until a profiler or a real requirement tells you otherwise.

Nothing on this page claims a speedup. Measure on your own project and your own target device.

## Install

1. Create a new project from Unity Hub with the **Universal 2D** or **Universal 3D** template (2D or 3D game). Both are
   empty projects with URP already configured; the 2D one uses the 2D renderer, the 3D one uses the 3D renderer.
2. Copy this topic's `Scripts` folder to `Assets/Code101/ProjectSetup/` in your project. Unity compiles it on its own.
   The menu **Code101 > Project Setup** appears when compilation finishes.
3. Copy the two files from `Templates` to the repository root (not into `Assets`) and rename them to `.gitignore` and
   `.gitattributes`.

No package is needed. If you want to follow the Active Input Handling and Project Auditor steps:
**Window > Package Manager** (the **Window** menu; the exact submenu name can differ between 6000.x builds), then install **Input System** and (optionally) **Project Auditor**.
You can also use the Package Manager's add-package-by-name route with `com.unity.project-auditor`.

## Set up

### 1. Folder structure and naming

Run **Code101 > Project Setup > Create Folders**. It builds this tree under `Assets` (nothing is overwritten):

```text
Assets/
  _Project/
    Animations/   Art/{Materials, Models, Sprites, Textures}/   Audio/{Music, Sfx}/
    Data/   Prefabs/   Scenes/   Scripts/{Editor, Runtime}/   UI/
  _Sandbox/        scratch scenes and experiments; one subfolder per person
  ThirdParty/      Asset Store and downloaded plug-ins, never edited in place
  Settings/        created by the URP templates; leave it where the template put it
```

Why this shape:

- Your own content lives under one root (`_Project`). The leading underscore sorts it to the top, and it stays apart
  from template folders (such as `Settings`), plug-ins and package-created folders.
- Keep everything inside `Assets`; avoid extra loose folders next to it.
- Keep third-party content in `ThirdParty`, so a re-import shows exactly what changed and your own edits are easy to
  spot. Do not edit plug-ins in place without a note.
- Group by asset type first, feature second, and stay consistent. Decide early: Git sees a move as a delete plus an
  add, and file history can be lost. If the rules change, rename everything in one scripted pass.
- Move and rename inside the Unity Project window only, so the `.meta` file travels with the asset.
- Names: PascalCase, no spaces, descriptive and pronounceable, no abbreviations (`LargeButton`, not `lButton`).
  Use an underscore only to sort a folder first or to add a variant suffix (`Foliage_Normalmap`, `Building_LOD1`).
  A number suffix is only for real sequences (`Node0`, `Node1`). Use the spelling from the design document.
- Namespaces mirror the folders; for UI Toolkit style sheets use kebab-case for class names and element names.
- Only create folders you will fill. Git does not store empty folders, so the script puts a `.gitkeep` file in each
  empty one. Unity ignores files and folders that start with a dot (the manual lists "Hidden assets"), so the
  placeholder gets no `.meta` file and does not show up in the Project window.

### 2. Version control

**Meta files and serialization** (check, do not change unless needed):

1. **Edit > Project Settings > Version Control**. **Mode** must be **Visible meta files** (the default for projects
   that use Git). The other modes are **Hidden meta files** and **Perforce**. Commit every `.meta` file: it stores the
   asset GUID and the import settings, and a missing one breaks references on the next machine.
2. **Edit > Project Settings > Editor**, section **Asset Serialization**. **Mode** must be **Force Text** (the default).
   Scenes and prefabs are then stored as readable YAML, which Git can diff and merge. Leave **Reduce version control
   noise** alone unless your team has a reason (it writes references and similar YAML structures on one line).

**What to commit and what to ignore.** Commit `Assets`, `Packages` (`manifest.json` and `packages-lock.json`) and
`ProjectSettings`. Never commit `Library`, `Temp`, `Obj`, `Logs`, `UserSettings`, `Build`/`Builds` or generated IDE
projects. Rule of thumb: version only what Unity cannot regenerate. Here is the file in `Templates/gitignore.txt`:

```text
# Code101 Unity .gitignore. Copy to the repository root and rename to ".gitignore".
# Rule of thumb: commit only what Unity cannot regenerate (Assets, Packages, ProjectSettings).

# Unity generated folders
/[Ll]ibrary/
/[Tt]emp/
/[Oo]bj/
/[Ll]ogs/
/[Uu]ser[Ss]ettings/
/[Mm]emoryCaptures/
/[Rr]ecordings/

# Builds (keep automated native builds in a separate repository)
/[Bb]uild/
/[Bb]uilds/
*.apk
*.aab
*.unitypackage
*.app

# Generated IDE projects (Unity rewrites them from the asmdefs)
.vs/
.idea/
.vscode/
*.csproj
*.sln
*.slnx
*.suo
*.user
*.userprefs
*.pidb
*.booproj
*.svd
*.pdb
*.mdb
*.opendb
*.VC.db

# Crash and diagnostics output
crashlytics-build.properties
sysinfo.txt

# Operating system files
.DS_Store
Thumbs.db
ehthumbs.db
Desktop.ini

# Never ignore .meta files: they hold the asset GUIDs and import settings.
# Never ignore Packages/manifest.json or Packages/packages-lock.json.
# Never ignore ".gitkeep" placeholder files: they keep empty folders in Git.
```

**Git LFS.** Binary assets (textures, audio, models) cannot be diffed and Git stores every version whole, so history
grows fast. Git LFS keeps a small text pointer in history and the real data on the server. Run `git lfs install` once
per machine **before** the first `git add` of a large file; adding an LFS pattern after the files are already committed
does not move them (the `git lfs migrate` command rewrites history, so do it before sharing the repository). Check the
storage and bandwidth limits of your Git host. If your repository will hold many gigabytes of binaries, the Unity
e-book on project organization recommends a system built for large binaries (Unity Version Control or Perforce) over
Git plus LFS. The patterns below are a starting point; the line-ending rules are a common community convention, not
something the Unity manual prescribes. This is `Templates/gitattributes.txt`:

```text
# Code101 Unity .gitattributes. Copy to the repository root and rename to ".gitattributes".
# Run "git lfs install" once per machine BEFORE the first "git add" of a large file.

# Normalise line endings; let Git decide for everything it detects as text.
* text=auto

# Code and Unity YAML files are text: LF in the repository keeps diffs and merges clean.
*.cs text eol=lf
*.asmdef text eol=lf
*.asmref text eol=lf
*.json text eol=lf
*.shader text eol=lf
*.hlsl text eol=lf
*.cginc text eol=lf
*.uxml text eol=lf
*.uss text eol=lf
*.unity text eol=lf
*.prefab text eol=lf
*.asset text eol=lf
*.mat text eol=lf
*.meta text eol=lf
*.controller text eol=lf
*.anim text eol=lf
*.preset text eol=lf

# Images and textures (Git LFS)
*.png filter=lfs diff=lfs merge=lfs -text
*.jpg filter=lfs diff=lfs merge=lfs -text
*.jpeg filter=lfs diff=lfs merge=lfs -text
*.gif filter=lfs diff=lfs merge=lfs -text
*.bmp filter=lfs diff=lfs merge=lfs -text
*.tga filter=lfs diff=lfs merge=lfs -text
*.tif filter=lfs diff=lfs merge=lfs -text
*.tiff filter=lfs diff=lfs merge=lfs -text
*.psd filter=lfs diff=lfs merge=lfs -text
*.psb filter=lfs diff=lfs merge=lfs -text
*.exr filter=lfs diff=lfs merge=lfs -text
*.hdr filter=lfs diff=lfs merge=lfs -text

# Audio (Git LFS)
*.wav filter=lfs diff=lfs merge=lfs -text
*.mp3 filter=lfs diff=lfs merge=lfs -text
*.ogg filter=lfs diff=lfs merge=lfs -text
*.aif filter=lfs diff=lfs merge=lfs -text
*.aiff filter=lfs diff=lfs merge=lfs -text
*.flac filter=lfs diff=lfs merge=lfs -text

# Video (Git LFS)
*.mp4 filter=lfs diff=lfs merge=lfs -text
*.mov filter=lfs diff=lfs merge=lfs -text
*.webm filter=lfs diff=lfs merge=lfs -text
*.avi filter=lfs diff=lfs merge=lfs -text

# 3D models and source scenes (Git LFS)
*.fbx filter=lfs diff=lfs merge=lfs -text
*.obj filter=lfs diff=lfs merge=lfs -text
*.blend filter=lfs diff=lfs merge=lfs -text
*.dae filter=lfs diff=lfs merge=lfs -text
*.3ds filter=lfs diff=lfs merge=lfs -text
*.max filter=lfs diff=lfs merge=lfs -text
*.ma filter=lfs diff=lfs merge=lfs -text
*.mb filter=lfs diff=lfs merge=lfs -text
*.glb filter=lfs diff=lfs merge=lfs -text

# Fonts (Git LFS)
*.ttf filter=lfs diff=lfs merge=lfs -text
*.otf filter=lfs diff=lfs merge=lfs -text

# Archives and native plugins (Git LFS)
*.zip filter=lfs diff=lfs merge=lfs -text
*.7z filter=lfs diff=lfs merge=lfs -text
*.rar filter=lfs diff=lfs merge=lfs -text
*.dll filter=lfs diff=lfs merge=lfs -text
*.so filter=lfs diff=lfs merge=lfs -text
*.dylib filter=lfs diff=lfs merge=lfs -text
*.a filter=lfs diff=lfs merge=lfs -text
```

**Smart merge for scenes and prefabs.** Unity ships a tool, `UnityYAMLMerge`, that merges `.unity`, `.prefab` and
`.meta` files by their meaning instead of by line. For Git, add it to your Git configuration as a merge tool (the
Unity manual page "SmartMerge" shows this snippet; replace the path with the location of `UnityYAMLMerge` for your
Editor install, which the same page explains):

```text
[merge]
    tool = unityyamlmerge

[mergetool "unityyamlmerge"]
    trustExitCode = false
    cmd = '<path to UnityYAMLMerge>' merge -p "$BASE" "$REMOTE" "$LOCAL" "$MERGED"
```

You then run `git mergetool` when a scene or prefab conflicts. Smart merge helps, but it is a last resort: the habits
below prevent most conflicts.

**Scene and prefab collaboration habits.**

- Split a big scene into several smaller scenes and load them additively at runtime
  (`SceneManager.LoadSceneAsync` with `LoadSceneMode.Additive`), so two people can edit two parts at once.
- Put changes into prefabs, not into the scene. Prefab diffs are smaller and a prefab is edited by one person at a time
  far more often than a whole scene.
- Prefer nested prefabs and prefab variants over copies; do not turn a raw model file straight into a prefab, make a
  variant of its prefab.
- One task per commit, with a message that says what changed ("Added high score table to the menu"). Avoid
  `git commit -a` after the first commit and review the file list: Unity sometimes touches scenes, prefabs or sprite
  atlases without you meaning to, and those accidental changes are the ones that cause conflicts.
- Pull often, work on short-lived branches, merge through pull requests, and keep the whole team on one Unity version.
- If your version control supports locks, lock scenes and art files that cannot merge; otherwise say in chat who is
  editing which scene.

### 3. Editor settings: Enter Play Mode Options and Domain Reload

Pressing Play normally does two slow things: it reloads the scripting domain (resets all script state) and it reloads
the scene. Both take longer as the project grows. To skip them:

1. **Edit > Project Settings > Editor**, section **Enter Play Mode Settings**.
2. In **When entering Play Mode** choose one of **Reload Scene only** (domain reload off), **Reload Domain only**
   (scene reload off) or **Do not reload Domain or Scene**.

The cost of turning the Domain Reload off is the **static-state pitfall**. According to the Unity manual, with the
domain reload disabled: static variables keep their values between Play Mode sessions; static events keep their
subscribers; and non-serialized fields keep the values they had at the end of the last session. A static counter that
should start at zero does not, and a handler subscribed to a static event is called twice, then three times.
(A script change still triggers a domain reload as part of the asset refresh, so the problem hides until you press Play
twice without editing code.)

Recommendation: leave the default (both reloads on) while the project is small or you are still learning. Switch the
Domain Reload off only when waiting for Play Mode is a measurable annoyance, and in the same change make every class
that has static state reset it. The Unity manual's supported way for runtime scripts is a method marked
`[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]`. `StaticStateReset` wraps that:

```csharp
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Code101.ProjectSetup
{
    /// <summary>
    /// Central list of "reset my statics" callbacks that runs at the start of every Play Mode session.
    /// With Domain Reload disabled, static fields and static event subscribers survive between sessions.
    /// </summary>
    public static class StaticStateReset
    {
        private static readonly List<Action> _resetActions = new();

        /// <summary>Number of callbacks registered so far in this scripting domain.</summary>
        public static int RegisteredCount => _resetActions.Count;

        /// <summary>
        /// Registers a callback that puts a class's static state back to its start values.
        /// Registering the same method twice has no effect.
        /// </summary>
        /// <param name="resetAction">Callback to run before each Play Mode session.</param>
        public static void Register(Action resetAction)
        {
            if (resetAction == null)
            {
                throw new ArgumentNullException(nameof(resetAction));
            }

            if (!_resetActions.Contains(resetAction))
            {
                _resetActions.Add(resetAction);
            }
        }

        /// <summary>Runs every registered callback. An exception in one callback does not stop the others.</summary>
        public static void ResetAll()
        {
            for (int i = 0; i < _resetActions.Count; i++)
            {
                try
                {
                    _resetActions[i].Invoke();
                }
                catch (Exception exception)
                {
                    Debug.LogException(exception);
                }
            }
        }

        // SubsystemRegistration is the earliest runtime hook, so it runs before any scene object wakes up.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnEnterPlayMode()
        {
            ResetAll();
        }
    }
}
```

How it works: a class with static state registers its reset method in a static constructor, which runs the first time
the class is touched. If the class was touched in the previous session, the registration is still there (statics
survive), so the next session calls its reset first. If it was never touched, there is nothing dirty to reset.
For one or two classes you can skip the helper and put the attribute straight on a static method of that class.
Static fields that you only read (constants, lookup tables built once) do not need a reset.

Editor-only scripts with static state use `[InitializeOnLoad]` or `[InitializeOnEnterPlayMode]` instead, because
`RuntimeInitializeOnLoadMethod` is a runtime attribute (the manual describes both). Scripts that also run in Edit mode
cannot rely on a reset when leaving Play Mode, so reset on entering.

Other Editor-window habits worth setting now (all from the Unity productivity e-book, details in the manual):
**Edit > Preferences > Colors** has a Play Mode tint so you never edit a scene while playing and lose the changes;
**Edit > Shortcuts** lets the team share shortcut profiles.

### 4. Player settings essentials

Open **Edit > Project Settings > Player**. The top section is shared by all platforms; the rest is per platform tab.

| Where | Setting | What to do |
|-------|---------|------------|
| Top of Player | **Company Name**, **Product Name**, **Version** | Set real values now. The manual says Unity uses company and product name to locate the preferences file, so changing them after release moves where player preferences are stored. Bump **Version** for every build you give to anyone. |
| **Other Settings** | **Color Space** | **Linear** for new projects (the URP templates already use it). Gamma is for old low-end hardware. Changing it later can reimport assets and changes how everything looks. |
| **Other Settings** | **Active Input Handling** | **Input System Package (New)** for new projects. The choices are **Input Manager (Old)**, **Input System Package (New)** and **Both**. Choose New, install the package, and write input code against actions. Pick Both only while you migrate older code or a plug-in that still calls the old input API. Changing it makes Unity ask for an Editor restart [verify: not stated on the page that was read]. |
| **Other Settings** | **Scripting Backend** | **Mono** compiles fast and is fine while you iterate; **IL2CPP** converts to C++ and gives faster runtime code with longer builds. Some platforms require IL2CPP. A common routine: Mono locally, IL2CPP for release builds and for profiling. |
| **Other Settings** | **API Compatibility Level** | **.NET Standard 2.1** (smaller builds, full cross-platform support). Choose **.NET Framework** only when a library needs APIs that .NET Standard 2.1 lacks. It does not affect Editor-only code. |
| **Other Settings** | **Managed Stripping Level** | Leave the template default. Stripping removes unused managed code to shrink the build, but higher levels (**Medium**, **High**) can remove code that is only used through reflection and may need a `link.xml` file. Raise it only to meet a size target, and test a real build. |
| **Other Settings** | **Auto Graphics API** | Leave on unless you have a reason to restrict graphics APIs. |

The settings are also available in code through the `PlayerSettings` class, except Active Input Handling (see below).

### 5. Time, Physics, Physics 2D, Quality

**Time** (**Edit > Project Settings > Time**):

- **Fixed Timestep** is the interval for `FixedUpdate` and physics. The default is 0.02 s (50 steps per second).
  Leave it. A lower value is more accurate and costs more CPU; a higher value is cheaper but looser. If a frame takes
  longer than the step, Unity runs several steps in one frame to catch up, so a slow frame can make the next one slower.
- **Maximum Allowed Timestep** caps that catch-up work after a very slow frame. Leave the default.
- **Time Scale** is 1 by default; you change it from code for slow motion or pause.

**Physics** (**Edit > Project Settings > Physics**):

- Tab **Shared**: **Gravity** (world units per second squared; for a realistic game keep y negative) and the **Layer
  Collision Matrix**.
- Tab **GameObject**: **Default Solver Iterations** and **Default Solver Velocity Iterations**. More iterations make
  joints, stacks and ragdolls more stable at a CPU cost. Raise them only if you see jittery stacks or joints, and the
  manual notes that increasing gravity may call for more solver iterations.

**Physics 2D** (**Edit > Project Settings > Physics 2D**): **Gravity**, **Velocity Iterations**, **Position
Iterations** and a **Layer Collision Matrix** tab. Same advice: leave the defaults and change them for a reason.

**Layer collision matrix** (both physics windows): first define layers in **Edit > Project Settings > Tags and
Layers** (for example Player, Enemy, PlayerBullet, EnemyBullet, Ground, Pickup). Then untick every pair that should
never collide, for instance PlayerBullet with Player. Fewer checked pairs mean fewer collision pairs to test, and it
is much easier to set up on day one than to untangle on day 100. Using layers in queries (`Physics.Raycast` masks) is
a separate topic.

**Quality** (**Edit > Project Settings > Quality**):

- The **Levels** list is your quality tiers. Each level can point to its own **Render Pipeline** asset, and the list
  also sets which level is the default for each platform. Delete the levels you will not ship.
- A sensible start is three tiers: Low, Medium, High (two on mobile). With URP, give each tier its own **URP asset**
  (create them from the **Assets > Create > Rendering** menu, the entry named "URP Asset (with Universal Renderer)"
  [verify: menu path taken from the URP e-book, not re-checked in the 6000.0 manual]; the templates already
  contain assets in `Assets/Settings`) and lower shadow distance, shadow resolution, render scale and anti-aliasing on
  the lower tiers. If a level's **Render Pipeline** field is empty, Unity uses the asset assigned in
  **Edit > Project Settings > Graphics** (Default Render Pipeline Asset), which is a common source of confusion
  about which asset the Game view is really using. The Print Settings Report lists the asset of every level so you can
  see this.
- **VSync Count** synchronizes rendering with the display refresh. `QualitySettings.vSyncCount` is 1 by default on
  desktop. When `vSyncCount` is not 0, `Application.targetFrameRate` is ignored (desktop); with `vSyncCount = 0`,
  `targetFrameRate = -1` means "render as fast as possible". The manual recommends vSync over `targetFrameRate`
  because vSync is hardware synchronization while `targetFrameRate` is software timing and can microstutter.
- On mobile, set the frame rate in code for the platform (for example `Application.targetFrameRate = 60`, or 30 for a
  slow game to save battery) and check the platform page of the manual for how it interacts with vSync. Write frame
  budgets in milliseconds, not fps: 60 fps is 16.66 ms, 30 fps is 33.33 ms.

### 6. URP basics

- URP has two kinds of asset: the **URP Asset** (quality, shadows, lights, post-processing settings) and one or more
  **Universal Renderer** assets (rendering path and Renderer Features). The URP Asset holds a Renderer List and a
  camera can choose which renderer to use.
- Template choice: **Universal 2D** uses the **2D Renderer** (sprites, 2D lights); **Universal 3D** uses the Universal
  Renderer. Decide at project creation; you can convert later with **Window > Rendering > Render Pipeline Converter**,
  but with some work.
- Magenta materials after switching to URP mean a material still uses a Built-in shader. Run the converter, and
  rewrite custom shaders (the converter does not convert them).
- With a 2D Renderer in use, most 3D URP asset options do not apply.
- Rendering path (Forward, Forward+, Deferred) is chosen on the Universal Renderer asset. Leave the template default
  until a profile says otherwise.

### 7. Assembly definitions

By default every script in `Assets` compiles into one assembly, so changing one script recompiles all of them. An
assembly definition (`.asmdef`) gives a folder its own assembly. Use them when:

- the project has more than a handful of scripts (compile times and clear dependencies matter);
- you have editor-only code (an asmdef with **Platforms** limited to **Editor** keeps it out of builds);
- you write reusable code that must not depend on game code (a "core" assembly);
- you want tests (the Test Framework needs an asmdef).

How:

1. In the Project window select the folder that holds the scripts. **Assets > Create > Scripting > Assembly
   Definition**, name it after the assembly (`Code101.ProjectSetup`). The new assembly contains every script in that
   folder and its subfolders, except those in a subfolder that has its own asmdef.
2. Select the asmdef: in the Inspector add other asmdefs under **Assembly Definition References**; for editor code,
   under **Platforms**, choose **Any Platform** off and tick **Editor** only.
3. The dependency must go one way (Game depends on Core, never the reverse; Runtime never references Editor).
   Circular references are not allowed.

This is `Scripts/Runtime/Code101.ProjectSetup.asmdef`:

```json
{
  "name": "Code101.ProjectSetup",
  "rootNamespace": "Code101.ProjectSetup",
  "references": [],
  "includePlatforms": [],
  "excludePlatforms": [],
  "allowUnsafeCode": false,
  "overrideReferences": false,
  "precompiledReferences": [],
  "autoReferenced": true,
  "defineConstraints": [],
  "versionDefines": [],
  "noEngineReferences": false
}
```

and this is `Scripts/Editor/Code101.ProjectSetup.Editor.asmdef`; only `name` and `includePlatforms` differ:

```json
{
  "name": "Code101.ProjectSetup.Editor",
  "rootNamespace": "Code101.ProjectSetup",
  "references": [],
  "includePlatforms": [
    "Editor"
  ],
  "excludePlatforms": [],
  "allowUnsafeCode": false,
  "overrideReferences": false,
  "precompiledReferences": [],
  "autoReferenced": true,
  "defineConstraints": [],
  "versionDefines": [],
  "noEngineReferences": false
}
```

Keep the assembly name equal to the root namespace (`Code101.ProjectSetup`) and mirror the folder layout. Do not
split into many tiny assemblies; start with Runtime and Editor, then add Core or Tests when a real need appears.

### 8. Import presets

A **Preset** saves the settings of a component or an importer, so every new asset starts with the same values (for
example sprite import settings for your pixel art).

1. Select an asset (say a texture) and set its import settings the way you want them.
2. Click the preset selector (the slider icon) at the top right of the Inspector, choose **Create New**, name it, and
   save it in the project.
3. Open **Edit > Project Settings > Preset Manager**, choose **Add Default Preset**, pick **Importer**, and assign
   your preset in the **Preset** field. Use the **Filter** field to apply it only to some assets (for example by name).

Editing a preset later does not change assets you already applied it to; it affects new imports. The manual notes that
Project Settings, Preferences and built-in assets such as materials cannot be given default presets. Commit your
presets to version control so the whole team shares them.

### 9. Profiler and Project Auditor habit

- Open the Profiler from **Window > Analysis > Profiler**. Profile a **development build on the target device**, not
  only the Editor: the Editor adds overhead and its frame rate is not the build's. Think in milliseconds, compare a
  before and an after capture, and fix what the profile points to. Do not optimize by guess.
- **Project Auditor** is a package that analyzes scripts, assets and settings and reports issues. After installing it
  open **Window > Analysis > Project Auditor** and select **Start Analysis** (select **New Analysis** to reset a
  window that already has data). Run it at milestones, for example before a beta or a release build.
  [verify: the Project Auditor 1.0 manual page was read; confirm in your Package Manager that the version offered for
  your Editor build installs on Unity 6000.0.]

### 10. Run the report

Run **Code101 > Project Setup > Print Settings Report**. The Console shows one message with the key values and, in
brackets, the value from the checklist below, for example `Color Space: Linear    [checklist: Linear]`. It reads:
company, product, version, color space, active input handling, scripting backend, API compatibility, managed
stripping, fixed timestep, maximum allowed timestep, physics and physics 2D gravity and solver iterations, active
quality level, VSync count, `Application.targetFrameRate`, the Graphics default pipeline asset, the pipeline asset
of each quality level, and the Enter Play Mode options.

Notes: it reports the build target selected in **File > Build Profiles** (the platform tab the Editor is using);
the VSync value is for the active quality level; Domain/Scene Reload are only reported as "disabled" when
`EditorSettings.enterPlayModeOptionsEnabled` is true. Active Input Handling is **not** a documented `PlayerSettings`
property, so the report reads the serialized field `activeInputHandler` of `ProjectSettings/ProjectSettings.asset`
(0 = Input Manager (Old), 1 = Input System Package (New), 2 = Both). [verify: this field name and its values were not
found in the 6000.0 documentation; if the report says "unknown", read the setting in **Edit > Project Settings >
Player > Other Settings**.]

## Use it

Make a class with static state reset itself (the registration is the only line you add):

```csharp
public static class ScoreCounter
{
    private static int _score;

    public static int Score => _score;

    public static event Action<int> ScoreChanged;

    static ScoreCounter()
    {
        StaticStateReset.Register(Reset);
    }

    public static void Add(int points)
    {
        _score += points;
        ScoreChanged?.Invoke(_score);
    }

    private static void Reset()
    {
        _score = 0;
        ScoreChanged = null;
    }
}
```

Short form for a single class, without the helper:

```csharp
[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
private static void ResetStatics()
{
    _score = 0;
    ScoreChanged = null;
}
```

Subscribe and unsubscribe in matching Unity messages, as `ScoreCounterDemo` does:

```csharp
private void OnEnable()
{
    ScoreCounter.ScoreChanged += HandleScoreChanged;
}

private void OnDisable()
{
    ScoreCounter.ScoreChanged -= HandleScoreChanged;
}
```

The full files are in `Scripts/Runtime`. The Editor menu code is in `Scripts/Editor`: `ProjectFolderPlan.cs` holds the
folder list (edit it to change the tree), `ProjectFolderCreator.cs` holds the plain C# that creates folders (it takes
the Assets path as a parameter), and the two `*Menu.cs` files are thin menu adapters.

## Rules and numbers

### Checklist

| Setting (where) | Recommended value | Why |
|-----------------|-------------------|-----|
| Folder root (`Assets`) | One own root (`_Project`), `ThirdParty` and `_Sandbox` beside it | Keeps your files apart from plug-ins and templates; easy diffs after a plug-in update. |
| Names | PascalCase, no spaces, no abbreviations | Consistent search, scripting and command-line use. |
| Version Control > Mode | **Visible meta files** | Git needs the `.meta` files in the repository (GUIDs and import settings). |
| Editor > Asset Serialization > Mode | **Force Text** (template default) | Scenes and prefabs as YAML can be diffed and merged. |
| `.gitignore` | Use `Templates/gitignore.txt` | Never commit `Library`, `Temp`, `Obj`, `Logs`, `UserSettings`, builds. |
| `.gitattributes` | LFS for binary assets, LF for text | History does not bloat with big binaries; clean text diffs. |
| Commit habit | One task per commit, pull often, review the file list | Easy revert; fewer accidental scene or atlas changes. |
| Editor > Enter Play Mode Settings | Default (both reloads) until Play Mode wait hurts; if disabled, register static resets | Faster iteration against accurate session start. |
| Player > Company, Product, Version | Real values from day one | Preferences location depends on them; versions identify builds. |
| Player > Color Space | **Linear** | Correct lighting; the URP templates already use it. |
| Player > Active Input Handling | **Input System Package (New)** (Both only while migrating) | Rebindable, action-based input; one input path. |
| Player > Scripting Backend | Mono while iterating; IL2CPP for release builds where required | Faster iteration; faster runtime code in the shipped game. |
| Player > API Compatibility Level | **.NET Standard 2.1** | Smaller builds and cross-platform support. |
| Player > Managed Stripping Level | Template default | Higher levels can strip reflection-only code; test builds first. |
| Time > Fixed Timestep | **0.02** (template default) | 50 physics steps per second; change only with evidence. |
| Time > Maximum Allowed Timestep | Template default | Caps catch-up work after a slow frame. |
| Physics > Solver iterations | Template default; raise for unstable joints or stacks | More iterations cost CPU. |
| Physics / Physics 2D > Layer Collision Matrix | Untick every pair that never collides | Fewer collision pairs and fewer accidental hits. |
| Quality > Levels | 2 to 3 tiers; delete unused levels | Each tier is a tested configuration. |
| Quality > Render Pipeline (per level) | One URP asset per tier | Lower shadows, render scale and anti-aliasing on low tiers. |
| Quality > VSync Count | 1 on desktop | Hardware sync, no tearing; `targetFrameRate` is ignored then. |
| `Application.targetFrameRate` | Set in code on mobile (30 or 60); leave -1 on desktop | Battery and thermal limits. |
| Presets | Importer presets in Preset Manager | Every new asset starts with the team's settings. |
| Assembly definitions | Runtime + Editor asmdef per package of code | Fewer recompiles; Editor code never reaches a build. |
| Profiler and Project Auditor | At milestones, on a development build | Find real cost before guessing. |

### Leave as the template default

Unless you can say why, do not change these: **Fixed Timestep**, **Maximum Allowed Timestep**, **Time Scale**, solver
iterations (3D and 2D), **Managed Stripping Level**, **Auto Graphics API**, **Asset Serialization > Mode** (Force Text),
**Reduce version control noise**, the rendering path on the Universal Renderer, Physics **Default Contact Offset** and
**Bounce Threshold**, **Simulation Mode** (physics runs after `FixedUpdate`), **Auto Sync Transforms** (off by default).
[verify: the template default values of the solver iterations (commonly 6 and 1 in 3D, 8 and 3 in 2D) are not stated on
the 6000.0 manual pages that were read; the report prints the values in your project.]

## Demo scene

Menu: **Code101 > Demo Scenes > Project Settings**. It saves `Assets/Code101/ProjectSetup/Demo/ProjectSetupDemo.unity`
(built by `ProjectSetupDemoSceneBuilder`, nothing is added to Build Settings) and opens it. It needs the `Scripts`
folder copied to `Assets/Code101/ProjectSetup/` (Install step).

| GameObject | Scripts on it |
|------------|---------------|
| `Main Camera` | `Camera` (orthographic, size 5, solid dark background), tag `MainCamera`. |
| `Score Counter Demo` | `ScoreCounterDemo` (adds 1 point in `Start`), `ProjectSetupDemoPanel` (IMGUI overlay), `ScoreCounterDemoControls` (buttons and status line). |

In Play Mode:

1. Press Play. The panel shows `Score: 1`, because `ScoreCounterDemo` adds one point in `Start`, plus the number of
   registered resets.
2. Press **Add 1 point** a few times: the score in the status line goes up by one per press.
   **Log score to Console** prints the current score.
3. Stop. Set **Edit > Project Settings > Editor > Enter Play Mode Settings** on and choose **Do not reload Domain**.
4. Press Play again: with `StaticStateReset` in place the score starts at 1 again.
5. To see the pitfall, comment out `StaticStateReset.Register(Reset);` in `ScoreCounter`, let Unity recompile, press
   Play, press **Add 1 point**, stop and press Play again: the score no longer starts at 1 (the old value survives).
   Restore the line afterwards.
6. The settings report uses Editor-only code, so the panel has no button for it. Run **Code101 > Project Setup >
   Print Settings Report** from the menu.

## Common mistakes

| Mistake | Fix |
|---------|-----|
| Committing `Library` or `Temp` | Add `Templates/gitignore.txt` before the first commit; if it is already committed, remove it from the index with `git rm -r --cached Library`. |
| Missing `.meta` files in Git | Set **Visible meta files**, commit all `.meta` files, move assets only inside Unity. |
| An empty folder disappears for teammates, or Unity deletes it | Git does not store empty folders; commit its `.meta` and a `.gitkeep` file together (the menu does this). |
| Adding LFS patterns after the files are committed | Run `git lfs migrate import --include="*.png"` (rewrites history) before sharing, or accept that old files stay normal blobs. |
| Domain Reload off and score or singleton looks wrong in the second session | Reset static fields and static events in a `SubsystemRegistration` method (see `StaticStateReset`). |
| Editing a scene while in Play Mode | Set a Play Mode tint in Preferences > Colors. |
| One huge scene edited by everyone | Split into additive scenes and prefabs. |
| Switching to Linear color space at the end of the project | Decide on day one; changing later changes how every scene looks. |
| "Both" input handling forever | Migrate to the Input System and switch to New. |
| Changing Fixed Timestep to fix one jitter | Check Rigidbody interpolation and where you move objects first. |
| Raising Managed Stripping Level blindly | Build and test; add `link.xml` for reflection-only code. |
| Putting Editor scripts in the Runtime assembly | Use an Editor asmdef (`includePlatforms: ["Editor"]`) so builds do not break. |
| Circular asmdef references | Keep dependencies one-way: Game, then Core. Never Runtime to Editor. |
| Unity version differs between teammates | Agree on one Editor version per project and write it in the README. |

## Performance and lifetime

- `StaticStateReset` registers each callback once and holds it for the life of the scripting domain. `ResetAll` runs
  once per Play Mode session (and once at player start-up, where it has nothing to do), loops over a list with a plain
  `for`, and invokes already-created delegates. It allocates nothing after the registration.
- Do not call `Register` per frame; do it in a static constructor or one-time setup.
- A reset callback must not touch Unity objects that need a scene (it runs before the first scene loads).
- The Editor scripts run only when you click their menu items, are not part of builds, and use no per-frame code.
- Nothing here measures a speedup. The Domain Reload saving depends on the project; measure it yourself.

## Try it

1. Create a Universal 2D or 3D project. Copy `Scripts` to `Assets/Code101/ProjectSetup/`.
2. Run **Code101 > Project Setup > Create Folders**. Check the Console says how many folders were new, and look in the
   file explorer for `.gitkeep` files in the empty folders. Run it again: it reports 0 new folders and changes nothing.
3. Run **Code101 > Project Setup > Print Settings Report** and compare the lines with the checklist. Change one setting
   you disagree with, or write down why you keep the value.
4. Create an empty GameObject in a scene and add `ScoreCounterDemo`. Press Play, stop, press Play again: the Console
   says `score is 1` both times.
5. Set **Edit > Project Settings > Editor > Enter Play Mode Settings** to **Do not reload Domain or Scene**. Press Play,
   stop, press Play: still `score is 1` each time, because `StaticStateReset` resets it.
6. With that setting still on, temporarily comment out the line `StaticStateReset.Register(Reset);` in `ScoreCounter`
   and let Unity recompile. Press Play three times (stop between runs, do not edit scripts): the log says 1, 2, 3.
   That is the static-state pitfall. Restore the line, and set the Enter Play Mode setting back if you do not need it.
7. Optional: `git init`, copy the two templates, run `git status` and check that `Library` and `UserSettings` do not
   appear.

## With Pretzel

The tested version of this topic is the Pretzel `setup` package ([Packages/com.uee03.pretzel.setup](https://github.com/Uee03/Pretzel/tree/main/Packages/com.uee03.pretzel.setup)): its **Pretzel > Project Setup** window creates the folder structure, starts a 2D or 3D scene and installs recommended addons. This page uses only the Unity manual and the e-books below, and follows the Pretzel code style (explicit types, braces everywhere, `_camelCase` private fields, block-scoped namespaces).

## Sources

Unity e-books (paraphrased, no text or code copied):

- *Best practices for project organization and version control* (Unity, Unity 6 edition): folder layout, naming,
  `.meta` files, empty folders, scenes and prefabs, what to ignore, Git LFS, commit habits.
- *Tips to increase productivity with Unity 6*: Presets, Enter Play Mode settings, assembly definitions, Project
  Auditor, Build Profiles.
- *Optimize your game performance for consoles and PCs in Unity* (Unity 6 edition) and the matching mobile, XR and web
  edition: profiling habits, quality levels, fixed timestep, project configuration.
- *Introduction to the Universal Render Pipeline for advanced Unity creators* (Unity 6): URP assets, templates,
  quality tiers, converter.

Unity 6000.0 documentation (checked for the menu paths, setting names and APIs on this page):

- [Editor project settings reference](https://docs.unity3d.com/6000.0/Documentation/Manual/class-EditorManager.html)
- [Configuring how Unity enters Play mode](https://docs.unity3d.com/6000.0/Documentation/Manual/ConfigurableEnterPlayMode.html)
- [Enter Play mode with domain reload disabled](https://docs.unity.com/en-us/engine/6000.0/manual/programming-environment/code-reload-serialization/code-reloading-editor/domain-reloading)
- [Version Control project settings](https://docs.unity.com/en-us/engine/6000.0/manual/unity-editor/editor-settings-reference/comp-manager-group/class-version-control-settings)
- [SmartMerge (UnityYAMLMerge)](https://docs.unity.com/en-us/engine/6000.0/manual/get-started/project-configuration/version-control/smart-merge)
- [Player project settings reference](https://docs.unity3d.com/6000.0/Documentation/Manual/class-PlayerSettings.html) and the
  [Windows Player settings](https://docs.unity.com/en-us/engine/6000.0/manual/platform-specific/windows/playersettings)
- [Time project settings](https://docs.unity3d.com/6000.0/Documentation/Manual/class-TimeManager.html),
  [Physics settings](https://docs.unity3d.com/6000.0/Documentation/Manual/class-PhysicsManager.html),
  [Physics 2D settings](https://docs.unity.com/en-us/engine/6000.0/manual/unity-editor/editor-settings-reference/comp-manager-group/class-physics2dsettings),
  [Quality settings](https://docs.unity.com/en-us/engine/6000.0/manual/unity-editor/editor-settings-reference/comp-manager-group/class-quality-settings)
- [Organize scripts into assemblies](https://docs.unity3d.com/6000.0/Documentation/Manual/assembly-definition-files.html)
  and [Creating assembly assets](https://docs.unity.com/en-us/engine/6000.0/manual/programming-environment/script-compilation/assembly-definition-files/assembly-definitions-creating)
- [Preset Manager](https://docs.unity3d.com/6000.0/Documentation/Manual/class-PresetManager.html),
  [Create a preset asset](https://docs.unity.com/en-us/engine/6000.0/manual/assets-and-media/presets/creating-using),
  [Set default preset assets](https://docs.unity.com/en-us/engine/6000.0/manual/assets-and-media/presets/default)
- [Create a new project that uses URP](https://docs.unity3d.com/6000.0/Documentation/Manual/urp/creating-a-new-project-with-urp.html)
- [Project Auditor package](https://docs.unity3d.com/Packages/com.unity.project-auditor@1.0/manual/index.html)
- Script reference: `PlayerSettings`, `EditorSettings.enterPlayModeOptionsEnabled`, `EnterPlayModeOptions`,
  `RuntimeInitializeLoadType`, `Application.targetFrameRate`, `QualitySettings.vSyncCount`,
  `QualitySettings.GetRenderPipelineAssetAt`, `GraphicsSettings.defaultRenderPipeline`.

---
track: kotlin
level: 101
phase: 1
phase_name: kotlin-basics
lesson: 01
title: Install Android Studio and run your first Kotlin program
time: 75-90 min (most of it is downloading)
prerequisites: [none]
versions: { android-studio: "latest stable", kotlin: "2.4.21", gradle: "9.6.0" }
verified: 2026-12-07 on Windows 11, Gradle 9.6.0, JDK 25
source: source/kotlin/101-zero-to-hero/phase-1-kotlin-basics/01-install-and-first-program/
assets: []
---

# 01. Install Android Studio and run your first Kotlin program


## What you will be able to do
By the end of this lesson you will be able to:
- install Android Studio and explain what it is for;
- open a project folder and create files in it;
- write and run a Kotlin program that prints two lines;
- read the Run window to see whether the program worked.

## Recap
None, this is the start. You need no coding experience.

## Why it matters
Think of cooking. A **recipe** is a list of instructions, a **kitchen** is the place where you follow it, and the **cook** does the work. In this course the recipe is a **program** written in the **Kotlin** language, the kitchen is **Android Studio**, and the cook is your computer. Before you can bake anything you need a kitchen that works, so this lesson installs it and makes one tiny dish.

## What you will build
A project called `KotlinBasics` that prints two lines of text. You will reuse this same project in lessons 02 to 04.

```text
Hello, Kotlin!
I can write a program.
```

## Before you start
- A computer that meets the official requirements (https://developer.android.com/studio/install): 64-bit Windows 10 or later (Windows on ARM is not supported), macOS 12 or later on an Apple M1 or newer chip or a 6th-generation Intel Core or newer, or 64-bit Linux with glibc 2.31 or later and a Gnome, KDE or Unity desktop (Linux on ARM is not supported). Android Studio alone needs 8 GB RAM and 8 GB free disk; with the emulator (lesson 05) the minimum is 16 GB RAM and 16 GB free disk. Internet access.
- Time: about 75 to 90 minutes the first time. The downloads are large; you can read ahead while they run.
- Folder you will work in: `code101/kotlin-basics` inside your Documents folder (created in Step 6).
- Source pack (optional): every file is shown in full in this lesson, so you can follow without it. The finished code is in `packs/kotlin.zip` of https://github.com/Uee03/Code101 (**Code > Download ZIP**, or `git clone https://github.com/Uee03/Code101.git`) under `source/kotlin/101-zero-to-hero/phase-1-kotlin-basics/01-install-and-first-program/`.

### What to install (the whole track needs only this)
| Tool | Version | Why you need it | Installed in |
|---|---|---|---|
| Android Studio | current stable (the download page showed Rabbit 3 \| 2026.2.3 when this lesson was written) | The IDE: editor, build runner, emulator control. It carries its own Java runtime (JetBrains Runtime) for builds started from the IDE | Step 3 |
| JDK | 17 or newer (17 is the minimum of Android Gradle Plugin 9.5; the author's run used 25) | Runs Gradle when you type `gradlew` in a terminal; without it terminal builds fail | Step 2 |
| Android SDK Platform 37, Build-Tools 36.0.0 or newer, Platform-Tools, Emulator | as listed | Needed to build and run apps from lesson 05 on | Steps 4 and 5 |
| Hardware virtualization (WHPX on Windows, Hypervisor.framework on macOS, KVM on Linux) | n/a | Makes the emulator fast enough to use (lesson 05) | Step 1 |
| Gradle | 9.6.0 | The build tool. You do not install it; the project's wrapper downloads exactly this version | Steps 8 to 10 |
| Kotlin | 2.4.21 | The language. You do not install it; Gradle downloads the compiler plugin named in `libs.versions.toml` | Step 8 |

New words in this lesson: IDE, Android Studio, SDK, JDK, Gradle, wrapper, project, folder, file, Kotlin, program, function, string, Run window.

## Steps

### Step 1. Check that your computer can run the emulator (you need it from lesson 05)
**Where:** your operating system. **What you see:** a clear yes or no for each check. A restart may be needed.

- **Windows:** press **Ctrl+Shift+Esc** (Task Manager), open **Performance > CPU**. Bottom right it must say **Virtualization: Enabled**. If it says Disabled, restart the PC, open its BIOS or UEFI setup (the key is shown at start-up; often Del, F2 or F10) and switch on **Intel VT-x / Intel Virtualization Technology** or **AMD-V / SVM Mode**, then save and boot Windows again. Next switch on **Windows Hypervisor Platform** (WHPX, the hypervisor the emulator uses): open **Start**, type `Turn Windows features on or off`, tick **Windows Hypervisor Platform**, press **OK** and restart when asked. The same in one command, in PowerShell started with **Run as administrator**: `Enable-WindowsOptionalFeature -Online -FeatureName HypervisorPlatform -All` (it prints `RestartNeeded : True`; restart).
- **macOS:** nothing to switch on; the emulator uses Apple's built-in Hypervisor.framework.
- **Linux:** in a terminal run `egrep -c '(vmx|svm)' /proc/cpuinfo`; the output must be `1` or higher (`0` means the CPU or BIOS has virtualization off: enable VT-x or AMD-V in the BIOS). On Ubuntu or Debian install KVM with `sudo apt-get install qemu-kvm libvirt-daemon-system libvirt-clients bridge-utils cpu-checker`, then run `sudo kvm-ok`; it must print `KVM acceleration can be used`. Allow your user to use KVM with `sudo adduser $USER kvm`, then log out and in again.

You cannot run a hardware-accelerated emulator inside another virtual machine (VirtualBox, VMware or similar); in that case plan to use a real phone in lesson 05. Source: https://developer.android.com/studio/run/emulator-acceleration

### Step 2. Install a JDK
A **JDK** (Java Development Kit) contains the Java runtime that Gradle runs on. Android Studio has its own, so builds started with the green buttons already work; a JDK on your machine is what makes `gradlew` work in a terminal.

| System | Command | Where to run it |
|---|---|---|
| Windows | `winget install EclipseAdoptium.Temurin.17.JDK` | PowerShell |
| macOS | `brew install --cask temurin@17` | Terminal |
| Ubuntu, Debian | `sudo apt-get install openjdk-17-jdk` | Terminal |
| Fedora | `sudo dnf install java-17-openjdk-devel` | Terminal |

If the command is not available, download Temurin 17 from https://adoptium.net/temurin/releases/?version=17 and run the installer. **Open a new terminal** afterwards (an open one does not see the new program), then check:

```text
java -version
```
Expected result: the first line starts with `openjdk version "17.` (any 17 or newer is fine; the rest of the line differs per vendor and build). Typical failure: `'java' is not recognized as an internal or external command` (Windows) or `command not found: java` (macOS, Linux): you did not open a new terminal, or the install did not finish; repeat the command.

### Step 3. Install Android Studio
An **IDE** (integrated development environment) is one program that combines a text editor, a helper that checks your code, and buttons to run it. **Android Studio** is the official IDE for Android; it also runs plain Kotlin programs, which is how we start. Download page: https://developer.android.com/studio (it shows the current version and asks you to accept the terms).

- **Windows (PowerShell):** `winget install --id Google.AndroidStudio -e`. Or download the `.exe` from the page and double-click it; if Windows asks whether to allow changes, choose **Yes**, keep the default options, press **Next**, **Install** and **Finish** with **Start Android Studio** ticked.
- **macOS (Terminal):** `brew install --cask android-studio`. Or download the `.dmg`, double-click it and drag **Android Studio** onto **Applications**. Open it from Applications; if macOS asks whether you are sure, choose **Open**.
- **Linux (Terminal):** download the `.tar.gz` from the page, then `sudo tar -xzf ~/Downloads/android-studio-*.tar.gz -C /opt` and start it with `/opt/android-studio/bin/studio` (the folder is named `android-studio` inside the archive). On 64-bit Ubuntu the official page asks for 32-bit libraries first: `sudo apt-get install libc6:i386 libncurses5:i386 libstdc++6:i386 lib32z1 libbz2-1.0:i386` (on a newer Ubuntu a package name may not exist; leave that one out). On Fedora: `sudo yum install zlib.i686 ncurses-libs.i686 bzip2-libs.i686`. To get a launcher entry choose **Tools > Create Desktop Entry** inside Studio.

Expected result: Android Studio starts (Windows: **Start** menu entry **Android Studio**; macOS: Applications) and shows the **Setup Wizard** or the Welcome window. Check the version later with **Help > About** (macOS: **Android Studio > About Android Studio**).

### Step 4. Complete the first-run wizard
On first start Android Studio may ask whether to import settings: choose **Do not import settings**. The **Setup Wizard** then offers an install type: choose **Standard**. Pick a colour theme you like, press **Next**, read the summary, and accept the license agreements (each listed item must be accepted). Press **Finish**. The wizard downloads the **SDK** (software development kit: the Android tools and libraries; we need it from lesson 05). This can take 10 to 30 minutes.

Expected result: the **Welcome to Android Studio** window with the buttons **New Project** and **Open** (the exact list varies a little by version).

### Step 5. Make sure the SDK pieces for lesson 05 are installed
1. On the Welcome window choose **More Actions > SDK Manager**. (With a project open: **Tools > SDK Manager**. The same page is **Settings > Languages & Frameworks > Android SDK**; on macOS the menu is **Android Studio > Settings**.) At the top, **Android SDK Location** shows where the SDK lives; by default `C:\Users\<you>\AppData\Local\Android\Sdk` on Windows, `~/Library/Android/sdk` on macOS and `~/Android/Sdk` on Linux. Leave it.
2. Open the **SDK Platforms** tab. Tick the newest **Android 37** entry (tick **Show Package Details** in the lower right to see the exact `37.x` packages; the build file of lesson 05 asks for `37.2`, so tick **Android SDK Platform 37.2** if it is listed).
3. Open the **SDK Tools** tab. Make sure these are ticked: **Android SDK Build-Tools** (36.0.0 or newer; Android Gradle Plugin 9.5 needs at least 36.0.0), **Android SDK Platform-Tools** and **Android Emulator**.
4. Press **Apply**, accept the license in the dialog, press **Next** and **Finish** when the download ends.

Expected result: the entries you ticked show as installed (a tick without a download arrow). If something is missing, the Gradle sync of lesson 05 reports it and offers to install it (lesson 05, Step 7).

### Step 6. Create an empty project folder
Android Studio's **New Project** wizard builds Android apps. We want something simpler first, so we make the folder ourselves. A **folder** (also called a directory) is a container for files.

Windows (PowerShell), macOS and Linux (Terminal) in one command each:
```text
New-Item -ItemType Directory -Force -Path (Join-Path ([Environment]::GetFolderPath('MyDocuments')) 'code101\kotlin-basics')
```
```text
mkdir -p ~/Documents/code101/kotlin-basics
```
The first line is for PowerShell, the second for macOS and Linux. Or use your file manager: go to **Documents**, create `code101`, and inside it `kotlin-basics`. Expected result: an empty folder; on Windows its full name looks like `C:\Users\<you>\Documents\code101\kotlin-basics` (if OneDrive manages your Documents, the path contains `OneDrive`).

### Step 7. Open the folder in Android Studio
On the Welcome window press **Open**, select the `kotlin-basics` folder, and press **OK** (on macOS **Open**). If a dialog asks whether you trust the project, choose **Trust Project**: it is your own empty folder.

Expected result: the main window opens with the **Project** tool window on the left showing `kotlin-basics` with nothing inside. If the left panel is hidden press **Alt+1** (Windows, Linux) or **Cmd+1** (macOS). At the top of that panel there is a drop-down; choose **Project** (not **Android**), so you see real folders.

### Step 8. Create the build files
A **project** is a folder with your code plus instructions for building it. **Gradle** is the tool that reads those instructions, downloads what is needed and builds the project. Six small text files describe our project.

Right-click `kotlin-basics` in the Project panel, choose **New > File**, type the file name (for `gradle/libs.versions.toml` type the whole path with the slash; if Studio will not accept a name with a slash, create the folder first with **New > Directory**), press **Enter**, and paste the content. Save with **Ctrl+S** (macOS **Cmd+S**); Studio normally saves by itself.

**File: `settings.gradle.kts`**
```kotlin
pluginManagement {
    repositories {
        mavenCentral()
        gradlePluginPortal()
    }
}
dependencyResolutionManagement {
    repositories {
        mavenCentral()
    }
}
rootProject.name = "KotlinBasics"
```
- `pluginManagement { repositories { ... } }` tells Gradle where to download its plugins (add-ons for the build).
- `dependencyResolutionManagement` tells Gradle where to download libraries your code uses (none yet).
- `mavenCentral()` and `gradlePluginPortal()` are two big public download places.
- `rootProject.name` is the project's name.

**File: `build.gradle.kts`**
```kotlin
import org.jetbrains.kotlin.gradle.dsl.JvmTarget

plugins {
    alias(libs.plugins.kotlin.jvm)
}

java {
    sourceCompatibility = JavaVersion.VERSION_17
    targetCompatibility = JavaVersion.VERSION_17
}

kotlin {
    compilerOptions {
        jvmTarget.set(JvmTarget.JVM_17)
    }
}
```
- `import ...JvmTarget` lets us write `JvmTarget` instead of its long name.
- `plugins { alias(...) }` switches on the Kotlin plugin, so Gradle can compile `.kt` files. `libs.plugins.kotlin.jvm` is defined in the next file.
- `java { ... VERSION_17 }` and `jvmTarget.set(JvmTarget.JVM_17)` say "produce code that runs on Java 17 or newer". Both lines must agree, otherwise Gradle complains about a mismatch.

**File: `gradle/libs.versions.toml`** (a **version catalog**: one place that lists tool versions)
```toml
[versions]
kotlin = "2.4.21"

[plugins]
kotlin-jvm = { id = "org.jetbrains.kotlin.jvm", version.ref = "kotlin" }
```
- `[versions]` names a version once. `[plugins]` defines `kotlin-jvm`, which `build.gradle.kts` reaches as `libs.plugins.kotlin.jvm` (dashes become dots).

**File: `gradle.properties`**
```properties
org.gradle.jvmargs=-Xmx1g -Dfile.encoding=UTF-8
kotlin.code.style=official
```
- The first line gives Gradle 1 GB of memory and UTF-8 text. The second tells Kotlin tools to use the official code style.

**File: `gradle/wrapper/gradle-wrapper.properties`**
```properties
distributionBase=GRADLE_USER_HOME
distributionPath=wrapper/dists
distributionUrl=https\://services.gradle.org/distributions/gradle-9.6.0-bin.zip
networkTimeout=10000
validateDistributionUrl=true
zipStoreBase=GRADLE_USER_HOME
zipStorePath=wrapper/dists
```
- `distributionUrl` pins the Gradle version (9.6.0) the project uses, so every computer builds the same way. Android Studio downloads it the first time you sync (Step 9) and stores it in your user folder (`GRADLE_USER_HOME`).
- The other lines are the standard wrapper settings: where to keep the download, a 10 second network timeout, and a check that the address is an official one.
- A normal Gradle project also holds the files `gradlew`, `gradlew.bat` and `gradle/wrapper/gradle-wrapper.jar` (together the **wrapper**: a small launcher that downloads and runs exactly the Gradle version above). You do not type them; Step 10 generates them.

**File: `.gitignore`** (lists files that a version-control tool must not store; it also keeps the folder tidy)
```text
.gradle/
build/
.idea/
local.properties
*.hprof
```
- `.gradle/` and `build/` are folders Gradle creates; `.idea/` holds Studio settings; `local.properties` will hold your own machine paths (Android Studio creates it from lesson 05 on, never share it).

### Step 9. Let Gradle load the project
After the files exist Android Studio shows a banner such as **Load Gradle Project** or **Sync Now**, or an elephant icon in the toolbar (**Sync Project with Gradle Files**). Click it. The first sync downloads Gradle 9.6.0, the Kotlin plugin and libraries; this needs internet and can take several minutes. Watch the **Build** tool window at the bottom (**View > Tool Windows > Build**).

Expected result: the Build window ends with a green check or the words **BUILD SUCCESSFUL** (wording can vary). If it ends in red, read **Common mistakes** below.

### Step 10. Create the Gradle wrapper and check your terminal
The wrapper files from Step 8's explanation are generated by Gradle's built-in `wrapper` task.
1. Open the Gradle tool window: **View > Tool Windows > Gradle** (or the elephant icon at the right edge).
2. Expand `KotlinBasics` > **Tasks** > **build setup** and double-click **wrapper**. If there is no **Tasks** node, use the **Execute Gradle Task** button in the toolbar of that window, type `wrapper` and press **Enter**.
3. Expected result: the Build window ends with **BUILD SUCCESSFUL**, and the Project panel now lists `gradlew`, `gradlew.bat` and `gradle/wrapper/gradle-wrapper.jar`. `gradle/wrapper/gradle-wrapper.properties` still says `gradle-9.6.0-bin.zip` (the task keeps the values already in that file; if it shows another version, set `distributionUrl` back to the line shown in Step 8).
4. Open the terminal inside Studio: **View > Tool Windows > Terminal**. It starts in the project folder (the prompt ends with `kotlin-basics>` or `kotlin-basics %`).
5. Run the wrapper. Windows (PowerShell): `.\gradlew.bat --version`. macOS and Linux: `./gradlew --version` (if it says `Permission denied`, run `chmod +x gradlew` once).

Expected result (the first line after the dashes; other lines such as `Kotlin:`, `Launcher JVM:` and `OS:` differ per machine):
```text
Gradle 9.6.0
```
If the Gradle download has not happened yet you first see `Downloading https://services.gradle.org/distributions/gradle-9.6.0-bin.zip`. Typical failure: `ERROR: JAVA_HOME is not set and no 'java' command could be found in your PATH.` means Step 2 is missing or the terminal was opened before it: install the JDK and open a new terminal.

From now on, wherever a lesson says "from a terminal" it means this Terminal window in the project root, with `.\gradlew.bat` on Windows (PowerShell) and `./gradlew` on macOS and Linux.

### Step 11. Write your first program
1. Right-click `kotlin-basics` and choose **New > Directory**. Type `src/main/kotlin/lesson01` and press **Enter**. After a sync, Studio shows `src/main/kotlin` as a source folder (the folder where Kotlin code lives).
2. Right-click the `lesson01` folder and choose **New > File**. Name it `Hello.kt`. The ending `.kt` marks a Kotlin file.
3. Type the following (typing, not pasting, helps you remember; when Studio suggests completions, press **Tab**):

**File: `src/main/kotlin/lesson01/Hello.kt`**
```kotlin
package lesson01

fun main() {
    println("Hello, Kotlin!")
    println("I can write a program.")
}
```

Predict before you run: how many lines will the program print, and in which order?

## Run it
1. Open `Hello.kt`. Left of the line `fun main() {` (in the narrow gutter) there is a green triangle. If it is missing, wait until the progress bar at the bottom right ends (Studio is still indexing or syncing).
2. Click the triangle and choose **Run 'HelloKt'** (the name may show slightly differently). The first run builds the project, so give it a minute.
3. Read the **Run** window at the bottom (the window that shows what your program prints).

Expected output in the Run window:
```text
Hello, Kotlin!
I can write a program.
```
Studio may also print build messages around these lines and a closing line such as `Process finished with exit code 0`. Exit code 0 means "no problem". Only the two program lines are your program's own output.

If the Run window shows an error instead, you have an everyday problem, not a broken computer. Continue with the **Common mistakes** table.

### Build from the terminal (once)
In the Studio Terminal from Step 10, in the project root: Windows (PowerShell) `.\gradlew.bat compileKotlin --console=plain`; macOS and Linux `./gradlew compileKotlin --console=plain`. Expected: the last lines are `> Task :compileKotlin` and `BUILD SUCCESSFUL in 7s` (the number of seconds and tasks differ). Then stop the background build process with `.\gradlew.bat --stop` (macOS and Linux `./gradlew --stop`); expected `Stopping Daemon(s)` and a line saying one daemon was stopped (typical wording).

## How it works
Read the program from top to bottom:
- `package lesson01` says which group of code this file belongs to. The folder name `lesson01` and the package name match; that is the Kotlin convention.
- `fun main()` defines a **function**, a named block of instructions. A function called `main` is the **entry point**: the place where the computer starts running a program.
- The curly braces `{ }` hold the instructions of the function. Each instruction sits on its own line.
- `println("Hello, Kotlin!")` calls a ready-made function called `println`. It prints what is inside the brackets and starts a new line (the `ln` stands for "line").
- `"Hello, Kotlin!"` is a **string**: text between double quotes.

Behind the green triangle three things happened. Gradle (the build tool) compiled your `.kt` file, that means translated it into a form the computer understands; then Java's runtime started it; then the printed text appeared in the Run window.

A common misconception: the quotes are not printed. They only mark where the text starts and ends.

## Try it
Work in the same project; you do not need a new one.
1. **Guided:** create a new file `src/main/kotlin/exercise01/Recipe.kt` (new directory `src/main/kotlin/exercise01` first). Start from this starter:

**File: `src/main/kotlin/exercise01/Recipe.kt`**
```kotlin
package exercise01

fun main() {
    // TODO 1: print the line "Recipe: tea"
    // TODO 2: print the line "1. Heat water."
    // TODO 3: print the line "2. Add tea and water to a cup."
}
```
Replace each `// TODO` comment (a comment is a note for people that the computer ignores) by one instruction. Run it. Expected output:
```text
Recipe: tea
1. Heat water.
2. Add tea and water to a cup.
```
2. **Change:** make the card describe a recipe you know with at least three steps.
3. **Stretch (optional):** what happens if you remove the second `println` line and run again? What if you swap two lines? Write down your guess before you try.

<details><summary>Solution</summary>

**File: `src/main/kotlin/exercise01/Recipe.kt`**
```kotlin
package exercise01

fun main() {
    println("Recipe: tea")
    println("1. Heat water.")
    println("2. Add tea and water to a cup.")
}
```
Each TODO becomes one `println` call. The text inside the quotes is exactly what appears.

</details>

## Check yourself
1. What is the difference between Kotlin and Android Studio? <details><summary>Answer</summary>Kotlin is the language you write in. Android Studio is the program (IDE) in which you write, build and run it.</details>
2. What does `println("Hi")` print, and what do the quotes do? <details><summary>Answer</summary>It prints `Hi` and moves to a new line. The quotes only mark the start and end of the text.</details>
3. A friend's green triangle is missing next to `fun main()`. Name two things to check. <details><summary>Answer</summary>That the file is inside `src/main/kotlin` and that Gradle sync finished without red errors.</details>
4. What is Gradle's job? <details><summary>Answer</summary>It reads the build files, downloads what is needed and compiles and runs the project.</details>

## Common mistakes
| Symptom or error text | Cause | Fix |
|---|---|---|
| `Unresolved reference 'printn'` (typical message; the name matches what you typed) | A name is misspelled, for example `printn` instead of `println` | Fix the spelling; names are case sensitive, so `Println` is also wrong |
| Red underline and a message about a missing quote or an unclosed string (typical) | A closing `"` is missing | Add the missing quote at the end of the text |
| No green triangle beside `fun main()` | The file is not in `src/main/kotlin`, or the Gradle sync has not finished | Move the file into the right folder and sync again |
| The Build window shows `Could not resolve` or `Could not GET` lines (typical) | No internet connection or a blocking proxy while Gradle downloads | Connect to the internet and press the sync button again |
| Sync fails with a message about an unsupported Java or Gradle version (typical) | The Gradle JDK setting points to a JDK older than 17 | In **Settings > Build, Execution, Deployment > Build Tools > Gradle** (macOS: **Android Studio > Settings**) set **Gradle JDK** to the JetBrains Runtime that comes with Studio (an entry such as `jbr-17`, or `GRADLE_LOCAL_JAVA_HOME`) |
| `gradlew` is not found, or PowerShell says `The term 'gradlew.bat' is not recognized` (typical) | The wrapper was not generated yet (Step 10), or PowerShell needs the `.\` in front of a program in the current folder | Run Step 10, then type `.\gradlew.bat` (with the dot and backslash) |
| `ERROR: JAVA_HOME is not set and no 'java' command could be found in your PATH.` | No JDK for the terminal (Step 2), or the terminal was opened before the install | Install the JDK and open a new terminal; `java -version` must work |
| The emulator in lesson 05 will not start | Virtualization is off (Step 1) | Redo Step 1; lesson 05 has a real-phone alternative |

## Best practice
Use lowercase package names without underscores and four spaces for each indentation level, and let the IDE format your code. Source: Kotlin coding conventions https://kotlinlang.org/docs/coding-conventions.html

## Going further
- Try the same program in the browser at https://play.kotlinlang.org (nothing to install) to see that Kotlin itself is the same everywhere.
- The Android Studio user guide: https://developer.android.com/studio/intro

## Summary
- You installed a JDK and Android Studio, finished its setup wizard and added the SDK pieces lesson 05 needs.
- You created a project from six small text files and let Gradle load it.
- You generated the Gradle wrapper and ran `gradlew --version` in a terminal.
- You wrote `Hello.kt` and ran its `main` function to print two lines.
- You read the Run window and know that exit code 0 means success.

## Next lesson
02. Variables, types and null safety: storing values with names, and what to do when a value might be missing.

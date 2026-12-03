# Set up your machine

Install only what the track you chose needs. Every track's first lesson walks you through its own install step by step, for Windows, macOS and Linux. This page is the overview: what to install for which goal, where the official download is, and what to expect.

**Looking for the exact tools of one track, level or capstone?** [REQUIREMENTS](REQUIREMENTS.md) lists them per 101, 201 and 301 lesson set and per capstone, including the extras a later lesson installs (vcpkg, `uv`, `buf`, `kubectl`, `cargo-audit` and more).

If you are not sure which track to take, read [START-HERE](START-HERE.md) first. If something fails, see [TROUBLESHOOTING](TROUBLESHOOTING.md). Unknown words are explained in the [GLOSSARY](GLOSSARY.md).

## The one rule

**Install only what the track you chose needs.** You do not need Go to learn Python, and you do not need Docker to learn HTML. Each lesson says what it needs in its "Before you start" section, and the lesson that installs a tool tells you how to check it worked. After any install, close the terminal and open a new one: old terminals do not see new programs.

## What each track needs

| I want to learn | Install (details in the next section) |
|-----------------|----------------------------------------|
| Python | Python, VS Code |
| C# | .NET SDK, VS Code |
| Go | Go, VS Code |
| Rust | Rust (rustup); on Windows the Microsoft C++ build tools |
| Web (HTML, CSS, JavaScript, TypeScript) | VS Code and a browser; Node.js from [Web 101 lesson 10](../tutorials/web/101-zero-to-hero/phase-3-typescript-and-project/10-typescript-first-steps.md) on |
| Angular or React | Node.js, VS Code |
| C or C++ | A compiler and CMake, VS Code |
| Flutter | Git, Android Studio, the Flutter SDK |
| Kotlin | Android Studio |
| Databases | Docker (Postgres runs in a container; you do not install Postgres) |
| Docker | Docker Desktop (with WSL 2 on Windows) |
| Design Patterns | Python or the .NET SDK (you only need one) |
| System Architecture | A text editor and a browser; no programming language |
| Supabase | Docker Desktop, Node.js and the [Supabase CLI](https://supabase.com/docs/guides/local-development/cli/getting-started) (a free hosted project is an alternative for Supabase 101 lesson 01) |
| Ollama | Ollama; [Ollama 101 lesson 05](../tutorials/ollama/101-zero-to-hero/phase-2-building-with-ollama/05-python-chat-client.md) also uses Python |
| Authentik | See the [Authentik lesson](../tutorials/authentik/101-zero-to-hero/phase-1-identity-with-authentik/01-authentik-zero-to-hero.md) |
| A capstone | Docker, Git, and the language or framework of that capstone; see the capstone's README |

## The checklist

Tick what your goal needs. Commands and links are copied from the first lessons of each track; the lesson is the place to follow along step by step.

| Tool | Needed for | How to get it (official source) | Lesson with the full steps |
|------|------------|----------------------------------|----------------------------|
| **Git** | Every capstone, Flutter, version control | Windows: `winget install --id Git.Git -e --source winget`, then open a new terminal. macOS: run `git --version` and accept the Apple command line tools, or `brew install git`. Debian and Ubuntu: `sudo apt install git`. Windows download page: https://git-scm.com/downloads/win | [Git and GitHub](../capstones/platform/tutorials/phase-0-primers/01-git-and-github.md) |
| **VS Code** (editor) | Most tracks | https://code.visualstudio.com/download (Windows: `winget install --id Microsoft.VisualStudioCode -e`; macOS with Homebrew: `brew install --cask visual-studio-code`) | [Python 101 lesson 01](../tutorials/python/101-zero-to-hero/phase-1-foundations/01-hello-python.md) |
| **A terminal** | Every programming track | Already installed: Windows PowerShell, macOS Terminal, or your Linux terminal | The first lesson of your track |
| **Python** 3.12 or newer | Python, Ollama (lesson 05 on), Patterns, the Python backend | https://www.python.org/downloads/ ; Windows install notes: https://docs.python.org/3/using/windows.html ; Debian and Ubuntu: `sudo apt update` then `sudo apt install python3 python3-venv` ; other Linux: https://docs.python.org/3/using/unix.html | [Python 101 lesson 01](../tutorials/python/101-zero-to-hero/phase-1-foundations/01-hello-python.md) |
| **.NET SDK** (version 11) | C#, Patterns (C# version), the ASP.NET backend | Install hub: https://learn.microsoft.com/dotnet/core/install/ ; download: https://dotnet.microsoft.com/en-us/download/dotnet/11.0 ; Linux scripted install: https://learn.microsoft.com/dotnet/core/install/linux-scripted-manual | [C# 101 lesson 01](../tutorials/csharp/101-zero-to-hero/phase-1-foundations/01-hello-csharp.md) |
| **Go** 1.22.0 or newer | Go, the Go backend | https://go.dev/doc/install (older releases and exact filenames: https://go.dev/dl/) | [Go 101 lesson 01](../tutorials/go/101-zero-to-hero/phase-1-foundations/01-hello-go.md) |
| **Rust** (rustup) | Rust, the Rust backend | https://www.rust-lang.org/tools/install ; Windows prerequisites: https://rust-lang.github.io/rustup/installation/windows-msvc.html ; macOS and Linux: `curl --proto '=https' --tlsv1.2 -sSf https://sh.rustup.rs \| sh` ; Debian and Ubuntu also need `sudo apt install build-essential` | [Rust 101 lesson 01](../tutorials/rust/101-zero-to-hero/phase-1-foundations/01-hello-rust.md) |
| **Node.js** | Web 101 from lesson 10, Angular, React, the web capstones | https://nodejs.org/en/download . The web and React lessons pin Node 26.13.1 (https://nodejs.org/en/download/archive/v26.13.1); Angular's accepted versions are listed at https://angular.dev/reference/versions | [Angular 101 lesson 01](../tutorials/angular/101-zero-to-hero/phase-1-first-app/01-install-node-and-first-app.md), [React 101 lesson 01](../tutorials/react/101-zero-to-hero/phase-1-first-app/01-install-node-and-run-a-vite-app.md) |
| **C or C++ compiler and CMake** | C, C++, the desktop capstones | CMake: https://cmake.org/download/ . Windows (C++ lesson): `winget install --id Kitware.CMake -e`, then `winget install --id Microsoft.VisualStudio.BuildTools -e --override "--passive --wait --add Microsoft.VisualStudio.Workload.VCTools --includeRecommended"` ; or MSYS2 (https://www.msys2.org/) ; or Build Tools for Visual Studio (https://visualstudio.microsoft.com/downloads/). macOS: `xcode-select --install`, then `brew install cmake`. Debian and Ubuntu: `sudo apt update` then `sudo apt install build-essential cmake`. C++ lessons need a C++20 compiler and CMake 3.28 or newer; C 201 needs CMake 3.21 or newer. The desktop lessons also install **vcpkg** (a C and C++ library manager) in the lesson itself | [C 101 lesson 01](../tutorials/c/101-zero-to-hero/phase-1-foundations/01-hello-c.md), [C++ 101 lesson 01](../tutorials/cpp/101-zero-to-hero/phase-1-foundations/01-hello-cpp.md) |
| **Docker Desktop** (with **WSL 2** on Windows) | Docker, Databases, every capstone (Postgres and Keycloak run in containers) | Windows: `wsl --install -d Ubuntu-26.04`, then `wsl --update`, then the installer at https://docs.docker.com/desktop/setup/install/windows-install/ (choose WSL 2, Linux containers). macOS: https://docs.docker.com/desktop/setup/install/mac-install/ . Linux: https://docs.docker.com/engine/install/ | [Docker 101 lesson 01](../tutorials/docker/101-zero-to-hero/phase-1-containers/01-what-is-a-container.md) |
| **Android Studio** | Kotlin, Flutter, the mobile capstones | https://developer.android.com/studio | [Kotlin 101 lesson 01](../tutorials/kotlin/101-zero-to-hero/phase-1-kotlin-basics/01-install-and-first-program.md) |
| **Flutter SDK** | Flutter | https://docs.flutter.dev/install/manual (archive: https://docs.flutter.dev/install/archive). Check with `flutter doctor` | [Flutter 101 lesson 01](../tutorials/flutter/101-zero-to-hero/phase-1-first-app/01-install-and-first-app.md) |
| **JDK** (for Kotlin) | Kotlin | No separate install: Android Studio brings its own JDK (the embedded JetBrains Runtime). The lessons need Java 17 or newer; if Gradle complains, set **Gradle JDK** to the embedded one (see the troubleshooting table in the lesson) | [Kotlin 101 lesson 01](../tutorials/kotlin/101-zero-to-hero/phase-1-kotlin-basics/01-install-and-first-program.md) |
| **Ollama** | Ollama, the AI path | https://ollama.com/download . Windows: `irm https://ollama.com/install.ps1 \| iex` . macOS and Linux: `curl -fsSL https://ollama.com/install.sh \| sh` . OS guides: https://docs.ollama.com/windows, https://docs.ollama.com/macos, https://docs.ollama.com/linux | [Ollama 101 lesson 02](../tutorials/ollama/101-zero-to-hero/phase-1-first-steps/02-install-and-check.md) |

Visual Studio 2022 and later bundles CMake and a vcpkg command. If `cmake` or `vcpkg` is "not found", add the bundled folders to your PATH; [REQUIREMENTS](REQUIREMENTS.md#c-and-c-cmake-and-vcpkg) shows where they are, and why your own full vcpkg clone is the safer choice for the lessons.

Tools that are not listed here (for example Postgres, Keycloak and the Angular CLI) are not installed on your machine at all: Postgres and Keycloak run in Docker, and the Angular lessons run the CLI through `npx`.

## Windows, macOS and Linux notes

**Windows**
- The lessons use PowerShell. After installing anything, close PowerShell and open a new window.
- On Windows, `python` works after you install Python with the Python install manager from python.org. If it opens the Microsoft Store instead, Python 101 lesson 01 explains the fix (turn off the App execution alias).
- If `npm` prints "running scripts is disabled on this system", type `npm.cmd` and `npx.cmd` instead (explained in Angular 101 lesson 01).
- Docker Desktop needs WSL 2 and hardware virtualization turned on in the firmware. On a work computer, ask your IT team before changing that.
- Optional: you can cap how much memory WSL 2 may use with a `.wslconfig` file (Docker 101 lesson 01, Step 3).
- C and C++: the Microsoft C++ build tools are the recommended route; MSYS2 is the alternative.

**macOS**
- `xcode-select --install` gives you the command line tools (a C and C++ compiler, and Git). Homebrew (https://brew.sh) is optional but handy for `cmake` and `git`.
- The mobile lessons target Android. iOS and Xcode are not covered.

**Linux**
- The commands in the lessons use Debian and Ubuntu (`apt`). On another distribution use the official page for your system; most lessons link it.
- Docker on Linux: install Docker Engine on the host itself, not inside a WSL distribution.
- Some desktop and sanitizer lessons list extra system packages. They are named in the lesson.

## How much memory and disk

Only figures that the lessons state are listed here. For everything else, see the README of the capstone you chose.

| Tool | What the lessons say |
|------|----------------------|
| Docker Desktop on Windows | At least 8 GB RAM and hardware virtualization enabled |
| Docker Desktop on macOS | At least 4 GB memory |
| Flutter and Android Studio | About 15 GB of free disk; 8 GB of memory is enough and 16 GB is more comfortable for the emulator |
| Android Studio alone (Kotlin) | Several gigabytes of free disk; check the system requirements at https://developer.android.com/studio |
| Ollama on Windows | At least 4 GB for the application, plus room for each model you pull; Ollama 201 lesson 02 plans about 4 GB of downloads for comparing models |
| C desktop capstone | A place for a 3 GB vcpkg build cache; the first configure builds SDL3, curl and OpenSSL and can take a long time |
| C++ build tools on Windows | Several gigabytes of download and 10 to 30 minutes |

## Ports used on your machine

The shared Docker stack ([STACK.md](STACK.md)) lets you change the database, Keycloak and Authentik ports in one `.env` file with `python scripts/make_env.py --keycloak-port N --authentik-port N --postgres-port N`.

The Docker lessons publish ports on `127.0.0.1` only (your own computer). Stop one project before starting another that uses the same port.

| Host port | Used by |
|-----------|---------|
| 5432 | Databases track (Postgres) |
| 5433, 5434, 5435 | C# 201 lessons 08, 09 and 11 (one Postgres each). Do not give the shared Docker stack one of these ports |
| 8080 | Docker 101 sample web app |
| 8081 | Docker 101 second service |
| 5173, 4200 | Vite (React) and Angular development servers |
| 8000 | Capstone backends (one at a time; same contract, same port) |
| 8180 | Keycloak (platform capstone; avoids 8080) |
| 11434 | Ollama (native, not Docker) |

## Next

Pick a track in [tutorials](../tutorials/README.md) or a [learning path](paths/backend.md), and read the first lesson's "Before you start". Check [VERIFIED](VERIFIED.md) to see which lessons were run, and keep [PROGRESS](PROGRESS.md) to track what you finished.

# What to install, per track, level and capstone

[SETUP](SETUP.md) explains how to install each tool. This page answers the question before that: **which tools does the thing I picked need?** Find your track (or capstone) below, install what is in its row, and run the check at the end.

Install only what your row lists. Order is free; the "extras" are installed by the lesson that needs them, and you only need them if you reach that lesson.

Conventions used in the tables:
- **Needs** is installed once, by you, before the lesson (steps in [SETUP](SETUP.md)).
- **Installed by the lesson** is a command the lesson itself shows. You do not install it in advance.
- A tool in brackets, such as (Chrome or Edge), is needed by one lesson only.

## Tools every row assumes

A terminal, a code editor such as [VS Code](https://code.visualstudio.com/download), and an internet connection (packages restore from the official registries on the first build). **Python 3.12 or newer** is also needed for some tracks, and for every command that starts with `python scripts/` in this repository (the shared Docker stack, the lock script, the conformance script, the pack builder).

## Tracks

### Languages

| Track | 101 Zero to Hero | 201 Hero to Super Hero | 301 Super Hero to Legendary |
|-------|------------------|------------------------|------------------------------|
| [Python](../tutorials/python) | Python 3.12+ | Python, Docker. Installed by the lesson: `uv` (lesson 06) | Python |
| [C#](../tutorials/csharp) | .NET SDK 11 | .NET SDK, Docker, `curl`. Installed by the lesson: `dotnet-ef` (data lessons) | .NET SDK. BenchmarkDotNet comes from NuGet |
| [Go](../tutorials/go) | Go 1.22+ | Go, Docker | Go. Installed by the lessons with `go install`: `buf`, `protoc-gen-go`, `protoc-gen-go-grpc` (gRPC lesson), `govulncheck` (supply chain), `benchstat` (profiling, optional). The race detector (`go test -race`) needs a C compiler (cgo) |
| [Rust](../tutorials/rust) | Rust (rustup, which brings `cargo`). Windows: Microsoft C++ build tools. Debian and Ubuntu: `build-essential` | Rust | Rust. Installed by the lessons: `wasm32-unknown-unknown` target and `wasm-bindgen-cli` (WebAssembly lesson), `cargo-audit` and `cargo-deny` (supply-chain lesson) |
| [C](../tutorials/c) | A C compiler: MSVC Build Tools, or gcc or clang | A C compiler, **CMake 3.21+**, Git. Per lesson: `clang-tidy` and `cppcheck` (lesson 08), Valgrind on Linux (lesson 06), **vcpkg** (lesson 10, installed by the lesson) | Not written yet |
| [C++](../tutorials/cpp) | A C++20 compiler, **CMake 3.28+** | A C++20 compiler (some lessons use C++23 `std::expected`, so GCC 13+ or Visual Studio 2022 17.6+ is safest), **CMake 3.28+**, Git, **vcpkg** (lesson 07, installed by the lesson), **Ninja** on Linux and macOS. Linux desktop lesson: SDL3 development packages. Windows sanitizer lesson: WSL with Ubuntu | A C++20 compiler, CMake 3.28+, vcpkg, `ctest` and `cpack` (both come with CMake), Python. Fuzzing: Clang and clang-tidy. ThreadSanitizer: GCC or Clang on Linux or macOS (not MSVC) |
| [Software Design](../tutorials/design) | Lessons 01 to 07 and 17 to 19: a text editor and a browser. Code lessons 08 to 16: **Python 3.10+** and/or the **.NET SDK 11** (every code lesson shows both; one of them is enough) | Python 3.10+ and/or the .NET SDK. Diagram lessons: a text editor and a browser | Python 3.10+ and/or the .NET SDK (lesson 01 adds one NuGet package for C#). Lessons 11 to 19: a text editor and a browser |

### Web and mobile

| Track | 101 Zero to Hero | 201 Hero to Super Hero | 301 Super Hero to Legendary |
|-------|------------------|------------------------|------------------------------|
| [Web](../tutorials/web) | A browser. **Node.js 26.x and npm** from lesson 10 | Node.js, npm, Chrome or Edge (Lighthouse). The last lesson also builds a container: Docker | Node.js, npm, Chrome (Lighthouse runs through `npx`, nothing to install). One general level: the Angular parts (lessons 07, 09, 10, 11, 12, 15, 16) use the Angular CLI through `npx`, the React parts use Vite through `npm`; install only the part you follow |
| [Angular](../tutorials/angular) | Node.js and npm. The Angular CLI is **not** installed globally: lessons run it with `npx` | Node.js, npm | None: Angular topics at 301 are in Web 301 |
| [React](../tutorials/react) | Node.js and npm | Node.js, npm | None: React topics at 301 are in Web 301 |
| [Flutter](../tutorials/flutter) | Git, Android Studio (with its SDK and licences), **Flutter SDK 3.50+**. Check with `flutter doctor`. About 15 GB of disk | Same | Not written yet |
| [Kotlin](../tutorials/kotlin) | Android Studio (brings JDK 17+ and its Gradle; the project's Gradle wrapper `gradlew` downloads the Gradle version the lesson pins). Android SDK. About several GB of disk | Same | Not planned |

### Data and infrastructure

| Track | 101 Zero to Hero | 201 Hero to Super Hero | 301 Super Hero to Legendary |
|-------|------------------|------------------------|------------------------------|
| [Databases](../tutorials/databases) | Docker Desktop (Postgres runs in a container; you do not install Postgres) | Docker | Docker |
| [Docker](../tutorials/docker) | Docker Desktop (Windows: WSL 2 first) | Docker | Docker, Python, `kubectl` and `kind` (lesson 05), `helm` (lesson 06). All installed by you from the lesson's commands |
| [Authentik](../tutorials/authentik) | Docker (one lesson) | Not written | Not written |

Each lesson also has a "Before you start" section with its exact versions. The table above is the union for the track, so it never hides something the lessons need.

## Capstones

Every capstone needs **Docker (Linux containers)**, **Git** and **Python 3.10+**, because the platform (Postgres and Keycloak) runs in containers and the helper scripts are Python. Then add the language of the capstone. Pick any backend with any client: the pairs are listed in the [capstones README](../capstones/README.md).

| Capstone | Needs (in addition to Docker, Git and Python) | Host ports |
|----------|-----------------------------------------------|------------|
| [platform](../capstones/platform) | `curl` (in Windows 10+ and macOS; `sudo apt install curl` on Debian) | 5432, 8180 |
| [backend-python](../capstones/backend-python) | Nothing more (the service runs in Docker) | 5432, 8180, 8000 |
| [backend-dotnet](../capstones/backend-dotnet) | .NET SDK 11.0.100+ for a host build | 5432, 8180, 8000 |
| [backend-go](../capstones/backend-go) | Go 1.22+ for a host build, `curl` | 5432, 8180, 8000 |
| [backend-rust](../capstones/backend-rust) | Rust (rustup, `cargo`) for a host build | 5432, 8180, 8000 |
| [backend-supabase](../capstones/backend-supabase) | Node.js 22+ and the Supabase CLI 3.5.0 (`npx`), `curl`. Deno is optional | 54321 to 54323, 8000 |
| [backend-monolith](../capstones/backend-monolith) | .NET SDK 11.0.100+ for the host run and the tests | 5432, 8180, 8000, 15672 |
| [backend-microservices](../capstones/backend-microservices) | .NET SDK 11.0.100+ for the contract tests | 5432, 8180, 8000, 15672, 16686, 9090 |
| [web-angular](../capstones/web-angular) | Node.js 26 and npm 11 (the Angular CLI runs through `npx`) | 4200, 8200 |
| [web-react](../capstones/web-react) | Node.js 26.13.1 and npm 11.20.0 | 5173 |
| [mobile-flutter](../capstones/mobile-flutter) | Flutter SDK 3.50.1 (Dart 3.14.0), Android Studio, Android SDK platform 36, build-tools 36.0.0, NDK 28.2.13676358 | 8000 |
| [desktop-c](../capstones/desktop-c) | A C compiler (Windows: MSVC Build Tools), **CMake 3.21+**, **vcpkg**. vcpkg installs `sdl3`, `curl`, `cjson` and `openssl`; the first configure builds them and needs a place for about 3 GB of cache | 8000 |
| [desktop-cpp](../capstones/desktop-cpp) | A C++20 compiler, **CMake 3.28+**, **vcpkg**. vcpkg installs `sdl3`, `imgui`, `cpr`, `cpp-httplib`, `nlohmann-json`, `spdlog`, `tl-expected` and `catch2` (pinned baseline `9eec002df1cd109f8f104cd966a763daf9751489`) | 8000 |

The [practice capstones](../capstones/_practice) have no source code, so they need only the tools of the stack you choose to build them in.

## C and C++: CMake and vcpkg

These two are the tools people most often miss.

**CMake.** Install it from https://cmake.org/download/ or `winget install --id Kitware.CMake -e`. Visual Studio already bundles a copy: if `cmake` is not found, look in `<Visual Studio>\Common7\IDE\CommonExtensions\Microsoft\CMake\CMake\bin` and add that folder to your PATH.

**vcpkg.** The C and C++ lessons show how to clone and bootstrap vcpkg themselves:

```powershell
git clone https://github.com/microsoft/vcpkg.git "$HOME\vcpkg"
& "$HOME\vcpkg\bootstrap-vcpkg.bat" -disableMetrics
```

On macOS and Linux use `git clone https://github.com/microsoft/vcpkg.git "$HOME/vcpkg"` and `"$HOME/vcpkg/bootstrap-vcpkg.sh" -disableMetrics`. The presets read the `VCPKG_ROOT` environment variable (`$env{VCPKG_ROOT}/scripts/buildsystems/vcpkg.cmake`), so set it and add the folder to your PATH:

```powershell
[Environment]::SetEnvironmentVariable('VCPKG_ROOT', "$HOME\vcpkg", 'User')
```

Visual Studio 2022 and later also ships a vcpkg, in `<Visual Studio>\VC\vcpkg`, but do not use it for these lessons: it is not a git clone and has no `ports/` folder. The C lessons (10 and 11 of C 201, and the C capstone's lessons) have no `builtin-baseline` in `vcpkg.json` and need a full clone, otherwise the configure stops with `this vcpkg instance requires a manifest with a specified baseline`. Use your own full clone as above and point `VCPKG_ROOT` at it. Open a new terminal after changing any variable.

You never run `vcpkg install` yourself in the lessons: each project has a `vcpkg.json` manifest, and the first `cmake --preset ...` installs the libraries it lists.

<!-- generated-index:start -->
## Complete lists: tools, packages and Docker images

These pages are generated from the lesson and capstone source by `python scripts/gen_requirements.py`, so they always match the code. Open the one for what you picked.

**Tracks**

- [angular](../tutorials/angular/REQUIREMENTS.md)
- [authentik](../tutorials/authentik/REQUIREMENTS.md)
- [c](../tutorials/c/REQUIREMENTS.md)
- [cpp](../tutorials/cpp/REQUIREMENTS.md)
- [csharp](../tutorials/csharp/REQUIREMENTS.md)
- [databases](../tutorials/databases/REQUIREMENTS.md)
- [design](../tutorials/design/REQUIREMENTS.md)
- [docker](../tutorials/docker/REQUIREMENTS.md)
- [flutter](../tutorials/flutter/REQUIREMENTS.md)
- [go](../tutorials/go/REQUIREMENTS.md)
- [kotlin](../tutorials/kotlin/REQUIREMENTS.md)
- [python](../tutorials/python/REQUIREMENTS.md)
- [react](../tutorials/react/REQUIREMENTS.md)
- [rust](../tutorials/rust/REQUIREMENTS.md)
- [web](../tutorials/web/REQUIREMENTS.md)

**Capstones**

- [backend-dotnet](../capstones/backend-dotnet/REQUIREMENTS.md)
- [backend-go](../capstones/backend-go/REQUIREMENTS.md)
- [backend-microservices](../capstones/backend-microservices/REQUIREMENTS.md)
- [backend-monolith](../capstones/backend-monolith/REQUIREMENTS.md)
- [backend-python](../capstones/backend-python/REQUIREMENTS.md)
- [backend-rust](../capstones/backend-rust/REQUIREMENTS.md)
- [backend-supabase](../capstones/backend-supabase/REQUIREMENTS.md)
- [desktop-c](../capstones/desktop-c/REQUIREMENTS.md)
- [desktop-cpp](../capstones/desktop-cpp/REQUIREMENTS.md)
- [mobile-flutter](../capstones/mobile-flutter/REQUIREMENTS.md)
- [platform](../capstones/platform/REQUIREMENTS.md)
- [web-angular](../capstones/web-angular/REQUIREMENTS.md)
- [web-react](../capstones/web-react/REQUIREMENTS.md)

<!-- generated-index:end -->

## Check what you have

Run the commands of your row in a **new** terminal. Each prints a version; "not recognised" or "command not found" means it is missing or not on your PATH (see [TROUBLESHOOTING](TROUBLESHOOTING.md#command-not-found-path-not-refreshed)).

| Tool | Check |
|------|-------|
| Git | `git --version` |
| Python | `python --version` (`python3 --version` on macOS and Linux) |
| .NET SDK | `dotnet --version` |
| Go | `go version` |
| Rust | `rustc --version` and `cargo --version` |
| Node.js and npm | `node --version` and `npm --version` |
| CMake | `cmake --version` |
| vcpkg | `vcpkg version`, and `echo $env:VCPKG_ROOT` (PowerShell) or `echo $VCPKG_ROOT` |
| C or C++ compiler | `cl` (Visual Studio Developer prompt), `gcc --version`, or `clang --version` |
| Docker | `docker --version`, then `docker info` (fails if Docker Desktop is not running) |
| Flutter | `flutter doctor` |
| Java (Kotlin and the Android Gradle build) | `java -version` (Android Studio's own JDK is enough for Gradle) |

If you run the repository's lab checker (`python scripts/verify_labs.py <filter>`), a lesson reports **UNVERIFIED** with `tool not installed: <name>` when a tool in its `requires` list is not found on PATH. That is a setup problem, not a lesson failure: install the tool, open a new terminal and run the check again.

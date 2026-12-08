# Desktop client in C++20 with SDL3 and Dear ImGui

You will build a native **Tasks and Teams** desktop app for Windows, macOS and Linux. It signs in through the system browser (authorization code flow with PKCE and a loopback redirect), lists teams and projects, and creates, edits and deletes tasks with `If-Match`, cursor paging and RFC 9457 problem details. At the end you have a tested C++20 program, a release ZIP, and a client that works against any backend that passes the [platform](../platform/README.md) conformance script. Requirement ids are `D-01` to `D-27` (see the [TDD](TDD.md)).

| Chapter | Tutorial | Folder in the pack (`desktop-cpp/`) | Time |
|---|---|---|---|
| 01 Setup and window | [01](tutorials/phase-1-setup/01-setup-and-window.md) | `phase-1-setup/01-setup-and-window/` | 60 min |
| 02 HTTP and JSON client | [02](tutorials/phase-2-http/02-http-and-json-client.md) | `phase-2-http/02-http-and-json-client/` | 90 min |
| 03 Auth with PKCE | [03](tutorials/phase-3-auth/03-auth-pkce.md) | `phase-3-auth/03-auth-pkce/` | 120 min |
| 04 Screens, threading and state | [04](tutorials/phase-4-screens/04-screens-threading-state.md) | `phase-4-screens/04-screens-threading-state/` | 150 min |
| 05 Hardening and packaging (Catch2 tests, ZIP) | [05](tutorials/phase-5-ship/05-hardening-and-packaging.md) | `phase-5-ship/05-hardening-and-packaging/` | 90 min |

<!-- requirements-link -->
**What to install:** every tool, SDK, package and Docker image this capstone needs is listed in [REQUIREMENTS.md](REQUIREMENTS.md).

<!-- verify-status:start -->
> **Verification (generated from the verify record):** 2 of 5 labs pass, 3 not run yet. Last run 2026-11-23, Windows 11. A lab counts as verified when its code ran in a clean folder and printed what the lesson shows. Live state: [VERIFY-STATUS](../../docs/VERIFY-STATUS.md).
<!-- verify-status:end -->

**What was run (Windows 11, MSVC 14.52, CMake 4.3.1, vcpkg baseline `9eec002`):** all five snapshots build without warnings; the 20 Catch2 test cases pass (also under MSVC AddressSanitizer); the ship preset makes a working ZIP. **Not run:** browser sign-in against Keycloak, the screens (chapters 02 to 04 stay `verified: not yet run`), and everything on Linux and macOS. Commands for those are written from the official documentation; when a real message differs from the text, trust your tool.

## System diagram
**Diagram 1: System context and ports.** Open [diagrams/01-system-context.drawio](diagrams/01-system-context.drawio) (VS Code extension "Draw.io Integration", id `hediet.vscode-drawio`, or drag the file onto https://app.diagrams.net).

How to read it:
- Left to right: the person uses `tasks_desktop` on **your computer**; the **Docker Compose project** on the right holds Keycloak (`127.0.0.1:8180`), one backend API (`127.0.0.1:8000`) and PostgreSQL (`127.0.0.1:5432`).
- Sign-in: the app opens the system browser, the browser shows the Keycloak login page, Keycloak redirects the browser to the app's `LoopbackServer` on `127.0.0.1` and a port the OS chooses, and the listener hands the code to the app. The app then trades the code for tokens at Keycloak.
- Every later call goes from the app to the backend with the bearer token; the backend checks the token against Keycloak's JWKS keys and reads PostgreSQL.
- Blue boxes are code you build, green boxes are Docker services, dashed boxes are outside this project.

## What to install
Install everything below once. After each install close the terminal and open a new one, so that the new `PATH` is read. The Windows commands run in PowerShell; `winget` comes with Windows 11 (the "App Installer"). Linux commands are for Ubuntu 24.04 or newer; on another distribution install the packages with the same names from your package manager, and read the list of missing packages that vcpkg prints if a build stops.

**What each tool is for, the version, and how to check it.**

| Tool | Version the lessons use | Why you need it | Check command and expected output | Download |
|---|---|---|---|---|
| Git | any current 2.x | vcpkg is installed by cloning it | `git --version` prints `git version 2.` and more | https://git-scm.com/downloads |
| C++20 compiler | MSVC 14.4 or newer (run with 14.52); Apple Clang 15 or newer; GCC 12 or newer (or Clang 15 or newer) | compiles the app and every library | Windows: `& "${env:ProgramFiles(x86)}\Microsoft Visual Studio\Installer\vswhere.exe" -latest -products * -requires Microsoft.VisualStudio.Component.VC.Tools.x86.x64 -property installationVersion` prints a version number (empty output means the C++ workload is missing). macOS: `clang --version`. Linux: `g++ --version` shows version 12 or higher | https://learn.microsoft.com/en-us/cpp/overview/acquire-msvc |
| CMake | 3.28 or newer (run with 4.3.1) | the build system; reads `CMakePresets.json`. Install the newest 4.x on Windows so that it knows your Visual Studio version | `cmake --version` prints `cmake version 3.28` or higher | https://cmake.org/download/ |
| Ninja (macOS and Linux only) | any 1.x | the generator of the `macos` and `linux` presets (Windows uses the Visual Studio generator) | `ninja --version` prints a `1.` version | https://ninja-build.org/ |
| pkg-config and vcpkg's helper tools (macOS and Linux only) | any | vcpkg ports use them while building (`curl`, `zip`, `unzip`, `tar` download and unpack sources; `perl` and the kernel headers are needed by OpenSSL) | `pkg-config --version` (or `pkgconf --version`) prints a version | https://www.freedesktop.org/wiki/Software/pkg-config/ |
| SDL3 development libraries (Linux only) | none to pin; vcpkg builds SDL3 3.4.18 | SDL3 needs the X11 and Wayland headers to open a window; you also need a desktop session (X11 or Wayland) | `dpkg -s libx11-dev` prints `Status: install ok installed` | https://wiki.libsdl.org/SDL3/README-linux |
| vcpkg | the tool of a current clone; libraries pinned by baseline `9eec002df1cd109f8f104cd966a763daf9751489` (release 2026.10.16) | downloads and builds SDL3, Dear ImGui, cpr, nlohmann-json, spdlog, tl-expected, OpenSSL, cpp-httplib and Catch2 | Windows: `& "$env:VCPKG_ROOT\vcpkg.exe" version`; macOS and Linux: `"$VCPKG_ROOT/vcpkg" version`. Prints `vcpkg package management program version` and a date | https://learn.microsoft.com/en-us/vcpkg/get_started/get-started |
| Python | 3.12 or newer | runs the platform's `conformance.py` | Windows: `python --version`; macOS and Linux: `python3 --version`. Prints `Python 3.12` or higher | https://www.python.org/downloads/ |
| Docker with Compose v2 | Docker 29.9.3 and Compose 5.7.0 were used; any current release works | runs Postgres, Keycloak and the backend (the app itself never runs in Docker) | `docker --version` and `docker compose version` print versions; `docker info` prints a `Server:` section (an error means Docker is not running) | https://www.docker.com/products/docker-desktop/ |
| Web browser | any current browser | shows the Keycloak login page | the sign-in step opens it by itself | - |
| curl | the one that ships with the OS | checks the backend by hand | Windows: `curl.exe --version`; macOS and Linux: `curl --version` | https://curl.se/download.html |

**Install commands.** Run the row for your system once.

| Tool | Windows (PowerShell) | macOS (Terminal) | Linux (Ubuntu 24.04 or newer, Debian-style) |
|---|---|---|---|
| Git | `winget install --id Git.Git -e` | `brew install git` | `sudo apt install -y git` |
| C++20 compiler | `winget install --id Microsoft.VisualStudio.BuildTools -e --override "--passive --wait --add Microsoft.VisualStudio.Workload.VCTools --includeRecommended"` (installs the workload "Desktop development with C++") | `xcode-select --install`, then click **Install** in the window that opens | `sudo apt install -y build-essential` (Ubuntu 24.04 gives GCC 13) |
| CMake | `winget install --id Kitware.CMake -e` | `brew install cmake` | `sudo apt install -y cmake` (Ubuntu 24.04 ships 3.28; on an older release use `pip install cmake` or Kitware's APT repository) |
| Ninja | not needed | `brew install ninja` | `sudo apt install -y ninja-build` |
| pkg-config and helpers | not needed | `brew install pkgconf` | `sudo apt install -y pkg-config curl zip unzip tar perl linux-libc-dev` |
| SDL3 development libraries | not needed | not needed (the Xcode command line tools are enough) | `sudo apt install -y libx11-dev libxft-dev libxext-dev libwayland-dev libxkbcommon-dev libegl1-mesa-dev libibus-1.0-dev` |
| vcpkg | "Install vcpkg" below | "Install vcpkg" below | "Install vcpkg" below |
| Python | `winget install --id Python.Python.3.12 -e` | `brew install python@3.12` | `sudo apt install -y python3` |
| Docker | `winget install --id Docker.DockerDesktop -e`, then start **Docker Desktop** | `brew install --cask docker`, then open **Docker** from Applications | Docker Engine and the Compose plugin: follow https://docs.docker.com/engine/install/ubuntu/, then `sudo usermod -aG docker $USER` and log out and in |
| curl | built into Windows 10 and 11: always type `curl.exe` (in Windows PowerShell 5.1 plain `curl` is a different command) | built in | `sudo apt install -y curl` |

macOS needs [Homebrew](https://brew.sh) for the `brew` commands. No editor is required; any text editor works. Disk: vcpkg compiles the libraries from source, which needs several gigabytes in vcpkg's build and cache folders, plus a few gigabytes for the Docker images (typical figures; check your free space before you start).

**Platform notes.** The `macos` preset targets Apple silicon (triplet `arm64-osx`). On an Intel Mac change that one line in `CMakePresets.json` to `"VCPKG_TARGET_TRIPLET": "x64-osx"`. The `linux` preset uses `x64-linux`; on an ARM64 Linux machine change it to `arm64-linux`. Keep the path to your project short on Windows (for example `C:\code101`), because deep folders and long file names can hit the Windows path-length limit during the library builds.

### Install vcpkg
Do this once. vcpkg must be a full clone (with history), because `builtin-baseline` in `vcpkg.json` is a commit id that has to exist in your copy.

**Windows (PowerShell):**
```powershell
git clone https://github.com/microsoft/vcpkg.git "$HOME\vcpkg"
& "$HOME\vcpkg\bootstrap-vcpkg.bat" -disableMetrics
[Environment]::SetEnvironmentVariable('VCPKG_ROOT', "$HOME\vcpkg", 'User')
```
**macOS (zsh):**
```bash
git clone https://github.com/microsoft/vcpkg.git "$HOME/vcpkg"
"$HOME/vcpkg/bootstrap-vcpkg.sh" -disableMetrics
echo 'export VCPKG_ROOT="$HOME/vcpkg"' >> ~/.zshrc
```
**Linux (bash):**
```bash
git clone https://github.com/microsoft/vcpkg.git "$HOME/vcpkg"
"$HOME/vcpkg/bootstrap-vcpkg.sh" -disableMetrics
echo 'export VCPKG_ROOT="$HOME/vcpkg"' >> ~/.bashrc
```
Close the terminal and open a new one. Check that `VCPKG_ROOT` is set: `echo $env:VCPKG_ROOT` (PowerShell) or `echo $VCPKG_ROOT`; it must print your vcpkg folder. Then run the version check from the table. The bootstrap script ends with the tool's version line (`vcpkg package management program version ...`).

### Docker Desktop settings (Windows and macOS)
1. Start Docker Desktop and wait until it reports that the engine is running. On the first start it may ask you to accept its licence terms and to install or update WSL 2; accept, and restart Windows if it asks.
2. Windows: open **Settings** (gear icon), **General**, and make sure **Use the WSL 2 based engine** is ticked (it is by default on Windows 11).
3. Memory: Keycloak is the largest container. If a container stops with exit code 137 (out of memory), give Docker more memory. With the WSL 2 engine create the file `%UserProfile%\.wslconfig` with exactly these two lines, then run `wsl --shutdown` and start Docker Desktop again: `[wsl2]` and `memory=4GB`. On macOS use **Settings**, **Resources**, **Memory**.

## Get the code
The code is the Code101 repository folder (called `<Code101>` below). Do not build inside it: unzip the pack into a short, empty folder instead, so that your build output stays out of the repository.

**Windows (PowerShell), run in `<Code101>`:**
```powershell
New-Item -ItemType Directory -Force C:\code101 | Out-Null
Expand-Archive -Path .\packs\desktop-cpp.zip -DestinationPath C:\code101
Expand-Archive -Path .\packs\backend-python.zip -DestinationPath C:\code101
```
**macOS and Linux (bash), run in `<Code101>`:**
```bash
mkdir -p ~/code101
unzip packs/desktop-cpp.zip -d ~/code101
unzip packs/backend-python.zip -d ~/code101
```
You now have `C:\code101\desktop-cpp\phase-1-setup\...` to `phase-5-ship\...` (macOS and Linux: `~/code101/desktop-cpp/...`) and the backend in `C:\code101\backend-python\phase-5-hardening\05-hardening\code`. Each chapter folder `phase-N-slug/NN-slug/code` is the whole app at the end of that chapter. If you type the app yourself, create one empty folder (for example `C:\code101\my-tasks-desktop`) and follow chapters 01 to 05 in it; the packs are for comparing and for starting at a later chapter.

## Configure
The app has no configuration file. Three environment variables change its behaviour; all are optional.

| Variable | Default | Change it? | Meaning |
|---|---|---|---|
| `API_BASE_URL` | `http://localhost:8000` | only if the backend runs elsewhere | The backend address. Must be `https`, or `http` for `localhost`, `127.0.0.1` or `[::1]`, without user name, query or fragment; anything else ends the program with exit code 2 |
| `OIDC_ISSUER` | `http://localhost:8180/realms/tasksteams` | only if you changed `KEYCLOAK_PORT` | Keycloak's issuer. It must equal the `issuer` in Keycloak's discovery document character for character; use `localhost`, not `127.0.0.1` |
| `SPDLOG_LEVEL` | `info` | optional | `debug` also logs one line per request (method, URL, status; never a token or body) |

Set a variable for the current terminal only, then start the program from the same terminal:

| Shell | Set | Remove |
|---|---|---|
| PowerShell | `$env:SPDLOG_LEVEL = "debug"` | `Remove-Item Env:SPDLOG_LEVEL` |
| bash or zsh | `export SPDLOG_LEVEL=debug` | `unset SPDLOG_LEVEL` |

The project files and where each is shown in full: `vcpkg.json` (libraries and baseline: [chapter 01](tutorials/phase-1-setup/01-setup-and-window.md) step 3, final version in [chapter 05](tutorials/phase-5-ship/05-hardening-and-packaging.md) step 1), `CMakePresets.json` (chapter 01 step 4, final in chapter 05 step 3), `CMakeLists.txt` (chapter 01 step 2, final in chapter 05 step 2) and `keycloak/tasks-desktop-client.json` ([chapter 03](tutorials/phase-3-auth/03-auth-pkce.md) step 1). You change none of them.

**The platform's `.env`.** The backend folder holds `.env.example` with the fake, local-only values used by Docker Compose. You copy it to `.env` (step 1 below) and change nothing unless a port is taken:

| Variable | Default | Change it? | Used for |
|---|---|---|---|
| `POSTGRES_DB`, `POSTGRES_USER`, `POSTGRES_PASSWORD` | `tasksteams`, `tasks_admin`, `tasks_admin_local_only` | no | the database and its owner |
| `POSTGRES_PORT` | `5432` | only on a port conflict | host port of PostgreSQL |
| `KEYCLOAK_ADMIN`, `KEYCLOAK_ADMIN_PASSWORD` | `kcadmin`, `kcadmin_local_only` | no | the Keycloak admin login you use in step 4 |
| `KEYCLOAK_PORT` | `8180` | only on a port conflict (then also set `OIDC_ISSUER`) | host port of Keycloak |
| `TASKS_NETWORK` | `tasksteams-net` | no | Docker network name |
| `TASKS_APP_PASSWORD` | `tasks_app_local_only` | no | password of the database role the API uses |

Never reuse these values outside this exercise, and never commit a `.env`.

**Ports.**

| Port | Used by | If it is taken |
|---|---|---|
| 8000 | backend API (fixed in the backend's Compose file) | find and stop the other program (below); this port cannot be changed without editing the Compose file |
| 8180 | Keycloak | set `KEYCLOAK_PORT=8181` in `.env`, and `OIDC_ISSUER=http://localhost:8181/realms/tasksteams` for the app; use `http://localhost:8181/admin` in step 4 |
| 5432 | PostgreSQL | set `POSTGRES_PORT=5433` in `.env` |
| random | the sign-in listener, chosen by the OS on every sign-in | nothing to configure |

Find the program that holds a port (here 8180): Windows `Get-NetTCPConnection -LocalPort 8180 -State Listen | Select-Object LocalAddress, LocalPort, OwningProcess`, then `Get-Process -Id <OwningProcess>`; macOS and Linux `lsof -nP -iTCP:8180 -sTCP:LISTEN`. Stop that program, or follow the table.

## Run it
Each step names its folder and what you should see. `<Code101>` is your repository folder; the examples use the unzipped packs in `C:\code101` (macOS and Linux: `~/code101`).

1. **Start the platform and the Python backend.** Folder: `C:\code101\backend-python\phase-5-hardening\05-hardening\code`. Docker must be running.

   Windows (PowerShell):
   ```powershell
   cd C:\code101\backend-python\phase-5-hardening\05-hardening\code
   Copy-Item .env.example .env
   docker compose -p platform up -d --build --wait
   ```
   macOS and Linux:
   ```bash
   cd ~/code101/backend-python/phase-5-hardening/05-hardening/code
   cp .env.example .env
   docker compose -p platform up -d --build --wait
   ```
   You see Docker pull and build images (the first start takes a few minutes), and the command ends with the containers `platform-db-1`, `platform-keycloak-1` and `platform-api-1` listed as healthy or started, and exit code 0. Check: `docker compose -p platform ps` lists the three services as running. Any other backend (ASP.NET, Go, Rust) works too: start it with its capstone's README; only port 8000 matters.

2. **Check the backend.** Any folder.
   ```powershell
   curl.exe http://localhost:8000/health
   ```
   (macOS and Linux: `curl http://localhost:8000/health`.) You see JSON that contains `"status":"ok"` and `"database":"up"`.

3. **Check the platform with its conformance script.** Same folder as step 1.
   ```powershell
   python scripts\conformance.py
   ```
   (macOS and Linux: `python3 scripts/conformance.py`.) The last line is `18 passed, 0 failed`.

4. **Import the `tasks-desktop` client into Keycloak.** The platform's realm has no client that accepts a loopback redirect, so this capstone ships a *partial import* file. Do this once after every start of a fresh platform (`down` removes it again). The file is `C:\code101\desktop-cpp\phase-5-ship\05-hardening-and-packaging\code\keycloak\tasks-desktop-client.json`.
   1. In a browser open `http://localhost:8180/admin` and sign in with user name `kcadmin` and password `kcadmin_local_only`. The admin console opens in the `master` realm.
   2. In the top left, click the realm selector (it shows `master`) and choose **tasksteams**.
   3. In the left menu click **Realm settings**.
   4. At the top right click the **Action** menu and choose **Partial import**.
   5. In the dialog, under **Resource file**, click **Browse** (or drag the file in) and select `tasks-desktop-client.json`. The dialog then shows "Choose the resources you want to import": make sure **Clients** is ticked.
   6. Under "If a resource already exists, specify what should be done" pick **Skip**.
   7. Click **Import**. You see "One record added." (typical wording).
   8. Check: click **Clients** in the left menu; the list now contains **tasks-desktop**.

   The client is public (no secret), allows only the standard code flow with PKCE S256, and has one redirect URI, `http://127.0.0.1/callback`. Keycloak accepts any port for an `http` redirect to `127.0.0.1`, `localhost` or `[::1]` (RFC 8252 section 7.3): the check is in Keycloak 26.8.2's `RedirectUtils.java`, which retries a loopback redirect with port 80. It has been read in the source, not yet observed in a run of this capstone.

5. **Build the finished app.** Folder: `C:\code101\desktop-cpp\phase-5-ship\05-hardening-and-packaging\code`.

   Windows (PowerShell):
   ```powershell
   cd C:\code101\desktop-cpp\phase-5-ship\05-hardening-and-packaging\code
   cmake --preset windows
   cmake --build --preset windows-debug
   ```
   macOS:
   ```bash
   cd ~/code101/desktop-cpp/phase-5-ship/05-hardening-and-packaging/code
   cmake --preset macos
   cmake --build --preset macos-debug
   ```
   Linux:
   ```bash
   cd ~/code101/desktop-cpp/phase-5-ship/05-hardening-and-packaging/code
   cmake --preset linux
   cmake --build --preset linux-debug
   ```
   The first `cmake --preset ...` runs vcpkg, which compiles every library: expect from about 3 minutes (chapter 01 libraries only) to about 18 minutes (the whole set, with OpenSSL taking about 10) on Windows; later runs reuse vcpkg's binary cache and take seconds. It ends with `-- Configuring done`, `-- Generating done` and `-- Build files have been written to: .../build/<preset>`. The build takes about 20 seconds and ends with a line naming `tasks_desktop` in `build\<preset>\out`.

6. **Start the app.** Same folder.
   ```powershell
   .\build\windows\out\tasks_desktop.exe
   ```
   (macOS: `./build/macos/out/tasks_desktop`; Linux: `./build/linux/out/tasks_desktop`.) A window titled "Tasks and Teams" opens with a **Sign in** button, and the terminal prints a line like `2026-12-08 10:15:02.123 [info] Tasks and Teams desktop starting, API at http://localhost:8000` (your date and time differ). The terminal stays busy until you close the window.

7. **Sign in.** Click **Sign in**. The window shows "Waiting for the browser..." and your default browser opens the Keycloak page "Sign in to your account". Enter user name `carol` and password `carol-local-fake` (a fake password from the platform's realm file) and click **Sign in**. The browser tab shows "You are signed in. You can close this tab and return to Tasks and Teams." and the app shows **Carol Member** and a **Sign out** button, with the teams **Platform Team (member)** and **Mobile Team (lead)** on the left.

8. **Use it.** Click **Mobile Team**, then the project **Mobile App**: the task table shows "Sign in with PKCE" and "Cache tasks offline". Click **New task**, type a title and click **Save**: the task appears. Edit it, change the priority and save: its version number goes up by one. Click **Sign out**: the window returns to the **Sign in** button. [Chapter 04](tutorials/phase-4-screens/04-screens-threading-state.md) walks through filters, conflicts and deletion step by step.

## Check it works
| Check | Where | Command | Expected |
|---|---|---|---|
| Backend contract | backend folder (step 1) | `python scripts\conformance.py` | last line `18 passed, 0 failed` |
| Unit tests | desktop `code` folder | `ctest --preset windows` (macOS `ctest --preset macos`, Linux `ctest --preset linux`) | `100% tests passed, 0 tests failed out of 20` |
| Release ZIP | desktop `code` folder | `cmake --preset ship-windows`, `cmake --build --preset ship-windows`, `cpack --preset ship-windows` | `CPack: - package: .../build/ship-windows/tasks-desktop-0.1.0-Windows.zip generated.` (Linux and macOS: the `ship-linux` or `ship-macos` presets) |
| Sign-in and screens | the app | steps 7 and 8 | as written there |
| No token in the log | the log folder | open `tasks.log` in the folder below and search for `Bearer ` and `eyJ` | no match |

The log file `tasks.log` is in the SDL preferences folder of the app: Windows `%APPDATA%\code101\tasks-desktop\`, macOS `~/Library/Application Support/code101/tasks-desktop/`, Linux `~/.local/share/code101/tasks-desktop/` (or `$XDG_DATA_HOME/code101/tasks-desktop/`).

## Stop and clean up
1. Close the app window (exit code 0).
2. Remove the Docker containers, volumes and image of the platform. Folder: the backend folder of step 1.
   ```powershell
   docker compose -p platform down -v --remove-orphans --rmi local
   ```
   Check: `docker compose -p platform ps` lists nothing. The Keycloak import of step 4 is gone with the container; repeat it after the next start.
3. Optional, to free disk: delete the `build` and `vcpkg_installed` folders of each chapter folder you built. The compiled libraries stay in vcpkg's binary cache (Windows `%LOCALAPPDATA%\vcpkg\archives`; macOS and Linux `~/.cache/vcpkg/archives`), which is why a rebuild is fast; delete that folder only if you want the space back.
4. Remove the environment variables you set (table in "Configure").

## Troubleshooting
| Symptom (typical message) | Cause | Fix |
|---|---|---|
| `Could not find toolchain file: "/scripts/buildsystems/vcpkg.cmake"` | `VCPKG_ROOT` is not set in this terminal | set it (see "Install vcpkg"), open a new terminal, check with `echo $env:VCPKG_ROOT` |
| `failed to 'git show' versions/baseline.json. This may be fixed by fetching commits with 'git fetch'.` | your vcpkg clone is shallow or older than the baseline | `git -C "$HOME/vcpkg" fetch --unshallow` (or `git -C "$HOME/vcpkg" pull`), or clone again |
| `No CMAKE_CXX_COMPILER could be found` or CMake finds no Visual Studio (Windows) | the "Desktop development with C++" workload is missing | run the winget command of the table again, or open the Visual Studio Installer, **Modify**, tick **Desktop development with C++** |
| Configure stops inside the SDL3 build on Linux and lists missing packages | X11 or Wayland development packages are missing | install the packages from the table; install whatever the message names; configure again |
| `bash: ./bootstrap-vcpkg.sh: /bin/bash^M: bad interpreter` | vcpkg was copied from Windows with CRLF line endings | clone vcpkg inside the macOS or Linux shell |
| `Bind for 127.0.0.1:8180 failed: port is already allocated` (also for 8000 and 5432) | another program or an old stack holds the port | see "Ports" in "Configure"; or `docker compose -p platform down -v --remove-orphans` in the backend folder |
| `failed to connect to the docker API ...` or `Cannot connect to the Docker daemon` | Docker is not running | start Docker Desktop and wait for the engine; Linux: `sudo systemctl start docker` |
| `python` opens the Microsoft Store or prints "Python was not found" (Windows) | the Store's `python` shortcut answers instead of the installed Python | open a new terminal after the install; if it still happens, use `py -3 scripts\conformance.py` instead of `python scripts\conformance.py`, or switch the shortcut off in **Settings**, **Apps**, **Advanced app settings**, **App execution aliases** |
| `up --wait` ends with `dependency failed to start: container platform-keycloak-1 is unhealthy` | Keycloak needs a while to start on a slow machine, or Docker has too little memory | run the command again; `docker compose -p platform logs keycloak` shows why; raise Docker's memory (see "Docker Desktop settings") |
| Browser shows "Invalid parameter: redirect_uri" or "Client not found" | `tasks-desktop` is not imported (step 4), or the platform was recreated | repeat step 4 in realm **tasksteams** |
| The app shows "Cannot reach the server" | the backend is stopped, or `API_BASE_URL` is wrong | `curl.exe http://localhost:8000/health` (step 2); `docker compose -p platform ps` |
| The app shows "Unexpected identity provider" | `OIDC_ISSUER` differs from Keycloak's issuer | unset it, or use exactly `http://localhost:8180/realms/tasksteams` |
| Every call answers 401 after sign-in, or the app returns to the **Sign in** button | the access token lives 5 minutes; the refresh token was rotated away or the Keycloak session ended | click **Sign in** again |
| A banner says 429 | the backend allows 100 requests per minute per user | wait for the `Retry-After` seconds shown in the banner |
| `SDL_Init failed: No available video device` (Linux) | no desktop session (SSH, a container or a headless shell) | run the app in a graphical session |
| The window opens and closes at once | a start-up exception | read the `fatal:` line in the terminal; it names the SDL call that failed |
| CORS errors | not applicable: a native app sends no browser `Origin`; CORS affects only the web clients | none needed |

## Start reading
1. The [TDD](TDD.md) sections 1 to 4 (about 15 minutes): requirements `D-01` to `D-27`, architecture, the sign-in sequence.
2. Chapter [01](tutorials/phase-1-setup/01-setup-and-window.md). The chapters assume the readiness list in TDD section 14 (recommended lessons `cpp/101` 01 to 12; none is a gate). Terms: [glossary](GLOSSARY.md); exact versions and where they were read: [VERSIONS](VERSIONS.md).

## Limits
- Dear ImGui has no accessibility tree: screen readers cannot read this app. Keyboard navigation and display scaling are on.
- Tokens live in memory only; you sign in again after every start (TDD section 4 names what a product would use per operating system).
- No code signing, notarisation, auto update, or Linux packaging beyond a ZIP (chapter 05 names them).

Neighbours: [platform](../platform/README.md), [mobile-flutter](../mobile-flutter/README.md) (same contract, same phases for a phone), [desktop-c](../desktop-c/README.md) (the same app in C).

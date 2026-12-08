# Desktop client in C17 (SDL3, Nuklear, libcurl, cJSON)

You build a native desktop client for the shared "Tasks and Teams" platform in plain C17. At the end you have a program, `tasksteams`, that signs in with OAuth 2.0 authorization code + PKCE in your system browser (loopback redirect, RFC 8252), keeps tokens in memory only, lists teams, projects and tasks, creates, edits (`If-Match`, JSON merge patch), completes and deletes tasks, shows RFC 9457 problem details and a conflict view for a 412, and exits with `allocations outstanding: 0`. It also has a sanitizer preset, hardening flags and a CPack zip. Requirement ids are `D-xx` (see the [TDD](TDD.md)).

| Chapter | Tutorial | Folder in `packs/desktop-c.zip` (`desktop-c/`) | Time |
|---|---|---|---|
| 01 Setup and window | [01](tutorials/phase-1-setup/01-setup-and-window.md) | `phase-1-setup/01-setup-and-window/` | 90 min |
| 02 HTTP and JSON client | [02](tutorials/phase-2-http-json/02-http-and-json.md) | `phase-2-http-json/02-http-and-json/` | 150 min |
| 03 Auth: PKCE in the system browser | [03](tutorials/phase-3-auth/03-auth-pkce.md) | `phase-3-auth/03-auth-pkce/` | 150 min |
| 04 Screens and state | [04](tutorials/phase-4-screens/04-screens-and-state.md) | `phase-4-screens/04-screens-and-state/` | 180 min |
| 05 Hardening and packaging | [05](tutorials/phase-5-ship/05-hardening-and-packaging.md) | `phase-5-ship/05-hardening-and-packaging/` | 120 min |

Each `NN-slug` folder holds `code` (the whole app at the end of that chapter, not a patch), `exercise/starter`, `exercise/solution` (a single C file that uses only the standard library) and `verify.json`.

<!-- requirements-link -->
**What to install:** every tool, SDK, package and Docker image this capstone needs is listed in [REQUIREMENTS.md](REQUIREMENTS.md).

<!-- verify-status:start -->
> **Verification (generated from the verify record):** 1 of 5 labs pass, 4 not run yet. Last run 2026-11-23, Windows 11. A lab counts as verified when its code ran in a clean folder and printed what the lesson shows. Live state: [VERIFY-STATUS](../../docs/VERIFY-STATUS.md).
<!-- verify-status:end -->

**Diagram 1: System context.** Open [diagrams/01-system-context.drawio](diagrams/01-system-context.drawio) (VS Code extension "Draw.io Integration", id `hediet.vscode-drawio`, or drag the file onto https://app.diagrams.net).

How to read it:
- Blue box = the program you build (`tasksteams`). Green boxes = platform services that run in Docker (Keycloak, the backend, PostgreSQL). Dashed boxes = things outside your code (the person, the default browser).
- Sign-in path: `tasksteams` asks the browser to open the Keycloak login page (`SDL_OpenURL`); the browser redirects to a one-shot listener on `127.0.0.1:<port>/callback` inside `tasksteams`; `tasksteams` then sends the code and the PKCE verifier to Keycloak and receives tokens.
- Data path: `tasksteams` calls the backend on port 8000 with `Authorization: Bearer`; the backend fetches Keycloak's public keys (JWKS) to check the token and reads and writes PostgreSQL.

## 1. What to install

Install only what your operating system row says. After every install, close the terminal and open a new one (old terminals do not see new programs). All versions are the ones the chapters were written and run with; "or newer" means the next releases are expected to work but were not tried.

| Tool | Version | Why you need it | Install (Windows PowerShell / macOS / Debian-Ubuntu) | Check it (expected output) | Download |
|---|---|---|---|---|---|
| C compiler | Windows: MSVC from Build Tools for Visual Studio (19.52 was used). macOS: Apple clang. Linux: gcc 11 or newer or clang | compiles the C17 code and the libraries vcpkg builds | Windows: `winget install --id Microsoft.VisualStudio.BuildTools -e --override "--passive --wait --add Microsoft.VisualStudio.Workload.VCTools --includeRecommended"` (accept the administrator prompt; about 3 to 6 GB). macOS: `xcode-select --install`. Linux: `sudo apt update` then `sudo apt install -y build-essential` | Windows: `& "${env:ProgramFiles(x86)}\Microsoft Visual Studio\Installer\vswhere.exe" -latest -products * -requires Microsoft.VisualStudio.Component.VC.Tools.x86.x64 -property installationPath` prints an install folder. macOS: `clang --version` starts with `Apple clang version`. Linux: `gcc --version` starts with `gcc (` | https://visualstudio.microsoft.com/downloads/ (section "Tools for Visual Studio", Build Tools) |
| CMake | 3.21 or newer on macOS and Linux; 4.2 or newer on Windows (4.3.1 was used), because the current Build Tools are Visual Studio 2026 and only CMake 4.2+ can generate for it | configures and builds; reads the presets | Windows: `winget install --id Kitware.CMake -e`. macOS: `brew install cmake` (Homebrew from https://brew.sh). Linux: `sudo apt install -y cmake` | `cmake --version` prints `cmake version 3.21.0` or higher. If Linux prints a lower number, install a newer one from the download page | https://cmake.org/download/ |
| Git | 2.x | clones vcpkg (a full clone with history is required) | Windows: `winget install --id Git.Git -e --source winget`. macOS: `brew install git`. Linux: `sudo apt install -y git` | `git --version` prints `git version 2.` and more | https://git-scm.com/downloads |
| vcpkg | the tool and the registry you clone today (2026-11-30 was used) | builds SDL3, libcurl, cJSON and OpenSSL from source | not a package: [chapter 01, "Before you start", step 4](tutorials/phase-1-setup/01-setup-and-window.md#before-you-start) clones it into `~/vcpkg` and sets `VCPKG_ROOT` | `vcpkg version` or `& "$env:VCPKG_ROOT\vcpkg.exe" version` prints `vcpkg package management program version` | https://github.com/microsoft/vcpkg |
| Linux and macOS only: build helpers and (Linux) system libraries for SDL3 | Ubuntu 22.04 or newer, or Debian 12 or newer; any current macOS | vcpkg builds the libraries with these; SDL3 needs the X11 and Wayland development headers on Linux | the one `apt install` line (Linux) or `brew install pkg-config` (macOS) of [chapter 01, "Before you start", step 3](tutorials/phase-1-setup/01-setup-and-window.md#before-you-start) | `pkg-config --version` prints a version number | n/a |
| Docker Desktop (Windows, macOS) or Docker Engine (Linux), with Compose v2 | Docker 29.x and Compose 5.x were used; any Compose v2 or newer | runs PostgreSQL, Keycloak and the backend of the platform | Windows: `wsl --install` (restart the computer if it asks), then `winget install --id Docker.DockerDesktop -e`. macOS: installer from the download page. Linux: follow the Engine instructions for your distribution | `docker --version` prints `Docker version` and a number; `docker compose version` prints `Docker Compose version v` and a number (2 or higher); `docker ps` prints a table header and no error | https://docs.docker.com/desktop/ and https://docs.docker.com/engine/install/ |
| Python | 3.10 or newer | runs the platform's `scripts/conformance.py` and `scripts/call.py` (standard library only) | Windows and macOS: installer from the download page (Windows notes: https://docs.python.org/3/using/windows.html). Linux: `sudo apt install -y python3` | Windows: `python --version`. macOS and Linux: `python3 --version`. Prints `Python 3.10` or higher | https://www.python.org/downloads/ |
| A web browser | any current one, set as the default browser | shows the Keycloak login page | already on your computer | open any web page | n/a |

Docker Desktop settings (Windows and macOS): Settings, General, tick "Use the WSL 2 based engine" (Windows only, it is the default); Settings, Resources, give Docker at least 4 GB of memory (recommendation, not a measured minimum). Start Docker Desktop and wait until its window says the engine is running before you run any `docker` command.

You need about 3 GB of free disk space for vcpkg's build tree and cache. The first configure takes long (about 22 minutes on a shared Windows machine, because vcpkg builds zlib, cJSON, curl, OpenSSL and SDL3 once); later configures take seconds. Any text editor works; no extension is required.

## 2. Get the code

You can type every file from the chapters into your own folder (chapter 01 shows how) or work from the finished app, the `code` folder of chapter 05. To run the finished app, copy it into a work folder, so that the repository stays unchanged (the build adds `build/` and a vcpkg baseline line). Run these from the folder where you cloned Code101.

Windows PowerShell:
```powershell
New-Item -ItemType Directory -Force "$HOME\code101\desktop-c" | Out-Null
Copy-Item -Recurse capstones\desktop-c\source\phase-5-ship\05-hardening-and-packaging\code "$HOME\code101\desktop-c\app-final"
Get-ChildItem "$HOME\code101\desktop-c\app-final"
```
macOS and Linux:
```bash
mkdir -p "$HOME/code101/desktop-c"
cp -R capstones/desktop-c/source/phase-5-ship/05-hardening-and-packaging/code "$HOME/code101/desktop-c/app-final"
ls "$HOME/code101/desktop-c/app-final"
```
Expected: the listing shows `CMakeLists.txt`, `CMakePresets.json`, `vcpkg.json`, `keycloak`, `packaging` and `src`.

Without the repository, use the zip `packs/desktop-c.zip` instead: extract it (Windows PowerShell `Expand-Archive -Path packs\desktop-c.zip -DestinationPath "$HOME\code101\packs"`; macOS and Linux `unzip packs/desktop-c.zip -d "$HOME/code101/packs"`), check that `$HOME/code101/packs/desktop-c` holds the five folders `phase-1-setup` to `phase-5-ship`, and copy `phase-5-ship/05-hardening-and-packaging/code` from there to `$HOME/code101/desktop-c/app-final` with the same copy command as above.

From here on `APP` means `$HOME/code101/desktop-c/app-final` (or your own `app` folder after chapter 05).

## 3. Configure

The app reads three environment variables at start and one optional switch. It reads no `.env` file.

| Variable | Default | Change it? | Meaning |
|---|---|---|---|
| `TASKS_API_BASE` | `http://localhost:8000` | only if your backend uses another address | base URL of the backend |
| `TASKS_OIDC_ISSUER` | `http://localhost:8180/realms/tasksteams` | only if you changed `KEYCLOAK_PORT` | issuer of the Keycloak realm; compared as exact text with the discovery document |
| `TASKS_OIDC_CLIENT` | `tasks-desktop` | no | OAuth client id; must equal the client you import in "Run it", step 4 |
| `TASKS_LOG` | unset (off) | optional, chapter 05 | `1` prints one redacted line per request on stderr |

Set one for the current terminal only. Windows PowerShell: `$env:TASKS_LOG = "1"`; remove it with `Remove-Item Env:TASKS_LOG`. macOS and Linux: `export TASKS_LOG=1`; remove it with `unset TASKS_LOG`.

The platform stack is configured by the `.env` file of the backend folder (you copy it from `.env.example` in "Run it", step 2; the example values are disposable and are not secrets). The values that matter for this client:

| Variable in `.env` | Default | Change it? | Meaning |
|---|---|---|---|
| `KEYCLOAK_ADMIN`, `KEYCLOAK_ADMIN_PASSWORD` | `kcadmin`, `kcadmin_local_only` | no (local practice only) | login of the Keycloak admin console, used once to import the client |
| `KEYCLOAK_PORT` | `8180` | only on a port conflict | host port of Keycloak; if you change it, also set `TASKS_OIDC_ISSUER` to `http://localhost:<port>/realms/tasksteams` |
| `POSTGRES_PORT` | `5432` | only on a port conflict | host port of PostgreSQL |
| `POSTGRES_PASSWORD`, `TASKS_APP_PASSWORD` | `tasks_admin_local_only`, `tasks_app_local_only` | no | database passwords of the throwaway database |

Test users of the realm (fake, local only): `alice` / `alice-local-fake` (role admin, leads Platform Team), `bob` / `bob-local-fake` (member of both teams), `carol` / `carol-local-fake` (member of Platform Team, leads Mobile Team).

Ports:

| Port | Used by | Find who holds it | Fix |
|---|---|---|---|
| 8000 | backend API | Windows: `Get-NetTCPConnection -LocalPort 8000 -State Listen \| Select-Object OwningProcess` then `Get-Process -Id <that number>`. macOS and Linux: `lsof -i :8000` | stop that program (the backend compose file fixes 8000) |
| 8180 | Keycloak | the same commands with 8180 | stop that program, or set `KEYCLOAK_PORT=8190` in `.env` and `TASKS_OIDC_ISSUER` as above |
| 5432 | PostgreSQL | the same commands with 5432 | stop a local PostgreSQL, or set `POSTGRES_PORT=5433` in `.env` |
| random, 127.0.0.1 only | the app's one-shot sign-in listener | n/a | none needed; the operating system picks a free port and Keycloak accepts any port for `http://127.0.0.1/*` |

**Diagram 2: Deployment and ports.** Open [diagrams/03-deployment-and-ports.drawio](diagrams/03-deployment-and-ports.drawio) (same viewer as Diagram 1).

How to read it: the large grey box is your computer; the yellow box is the Docker Compose project of the backend (containers `db`, `keycloak`, `api` on the network `tasksteams-net`, each published only on `127.0.0.1`); the blue box and the dashed browser run natively. Arrows are labelled with protocol and port; the dashed arrow is the browser's redirect back to the app's loopback port.

## 4. Run it

Every step names its folder. `BACKEND` means the `code` folder of the finished Python backend: `capstones/backend-python/source/phase-5-hardening/05-hardening/code` (inside `packs/backend-python.zip`: `backend-python/phase-5-hardening/05-hardening/code`). `APP` is the app folder from section 2. The Go, ASP.NET or Rust backend works as well; start it as its own README says, then continue at step 3.

1. Start Docker Desktop (Windows, macOS) or the Docker service (Linux) and run `docker ps`. Expected: a table header, no error.
2. Start the platform and the backend. In `BACKEND`:
   Windows PowerShell:
   ```powershell
   Copy-Item .env.example .env
   docker compose up -d --build --wait
   ```
   macOS and Linux:
   ```bash
   cp .env.example .env
   docker compose up -d --build --wait
   ```
   Expected (typical): the first start builds an image and takes about a minute; the command ends when the containers `db`, `keycloak` and `api` report `Healthy` or `Started`.
3. Check the stack. In `BACKEND`: `python scripts/conformance.py` (macOS and Linux: `python3 scripts/conformance.py`). Expected last line: `18 passed, 0 failed`.
4. Import the Keycloak client, once per stack (the platform realm has no loopback client; [chapter 03](tutorials/phase-3-auth/03-auth-pkce.md) explains every line of the file):
   1. Open `http://localhost:8180` in your browser, choose **Administration Console** and sign in as `kcadmin` / `kcadmin_local_only`.
   2. Top-left realm selector: choose **tasksteams**. Left menu **Clients**, then **Import client**.
   3. **Browse**, choose `APP/keycloak/tasks-desktop-client.json`, then **Save**.
   Expected (typical): the client `tasks-desktop` is in the client list. `docker compose down -v` deletes it; import it again after the next start.
5. Add the vcpkg baseline to your copy, once (the shipped `vcpkg.json` has none, because the hash must come from your own vcpkg clone). In `APP`. Windows PowerShell: `& "$env:VCPKG_ROOT\vcpkg.exe" x-update-baseline --add-initial-baseline`. macOS and Linux: `"$VCPKG_ROOT/vcpkg" x-update-baseline --add-initial-baseline`. Expected: `vcpkg.json` now contains a `"builtin-baseline"` line of 40 hexadecimal characters. Skip this step if you typed the app yourself in chapter 01 (you did it there).
6. Build the app. In `APP`, in a normal PowerShell or shell (CMake finds Visual Studio itself on Windows), with `VCPKG_ROOT` set as chapter 01 shows:
   ```powershell
   cmake --preset default
   cmake --build --preset default
   ```
   Expected: the first configure ends with `-- Build files have been written to:` and a path ending in `build/default` (after the long vcpkg build); the build ends without an error. On Windows the one harmless line `cl : command line warning D9025: overriding '/W4' with '/w'` is expected.
7. Start the app. Windows: `.\build\default\Debug\tasksteams.exe`. macOS and Linux: `./build/default/tasksteams`. Expected: a window titled **Tasks and Teams**.
8. Click **Sign in with the browser**. The browser opens the Keycloak login page. Sign in as `carol` / `carol-local-fake`. Expected: the browser shows `Sign-in finished. You can close this tab and return to the application.`; close the tab. The app window now shows the header `Tasks and Teams    <carol's display name> (carol), roles: ...` with a **Sign out** button and three columns.
9. In the left column click **Mobile Team**, then its project (key `MOB`), then a task in the middle column: the task opens in the form on the right.

## 5. Check it works

| Check | Expected |
|---|---|
| backend conformance (step 3) | last line `18 passed, 0 failed` |
| window | title `Tasks and Teams`, a sign-in panel |
| sign-in as carol | header with her display name and `(carol)`; the team list shows Platform Team (she is a member) and Mobile Team (she leads it) |
| edit a task title and press **Save** | the list row shows the new title |
| close the window, then read the terminal | last line `allocations outstanding: 0`; exit code 0 (Windows: `echo $LASTEXITCODE`; macOS and Linux: `echo $?`) |

## 6. Stop and clean up

1. Close the app window.
2. In `BACKEND`: `docker compose down -v --remove-orphans --rmi local`. Expected: the containers, the network `tasksteams-net`, the volume `pg_data` and the local image are removed. Check with `docker ps -a` (no `db`, `keycloak`, `api` rows).
3. Optional, in `APP`: delete the build output. Windows: `Remove-Item -Recurse -Force build, dist -ErrorAction SilentlyContinue`. macOS and Linux: `rm -rf build dist`.
4. Optional, to free vcpkg's disk space: delete the vcpkg binary cache, `%LOCALAPPDATA%\vcpkg\archives` on Windows or `~/.cache/vcpkg/archives` on Linux and macOS. The next configure then rebuilds the libraries.

## 7. Troubleshooting

| Symptom (typical message) | Cause | Fix |
|---|---|---|
| `docker: error during connect` or `Cannot connect to the Docker daemon` | Docker is not running | start Docker Desktop and wait for "engine running", or `sudo systemctl start docker` on Linux |
| `Bind for 127.0.0.1:8180 failed: port is already allocated` (also for 8000, 5432) | another program holds the port | the Ports table in section 3 |
| `docker compose up --wait` runs a long time before Keycloak is healthy | Keycloak starts slowly (about 30 seconds head start, up to 5 minutes of retries in its health check) | wait; if it still fails, `docker compose logs keycloak` |
| `No CMAKE_C_COMPILER could be found` | no C compiler; on Windows also a CMake older than 4.2 that cannot use the Visual Studio 2026 Build Tools | install the compiler row of section 1; on Windows make sure the workload "Desktop development with C++" is installed and `cmake --version` prints 4.2 or higher (`winget upgrade --id Kitware.CMake -e`, then a new terminal) |
| `Could not find a package configuration file provided by "SDL3"` or `Could not find toolchain file` | `VCPKG_ROOT` is not set in this terminal | set it as in chapter 01 step 4, delete the `build` folder, run `cmake --preset default` again |
| vcpkg stops with a message that lists packages (Linux) | system libraries for SDL3 are missing | run the `apt install` line of chapter 01, step 3, then the same command again |
| Keycloak page: `Invalid parameter: redirect_uri` or `Client not found` | the `tasks-desktop` client is not imported (or `down -v` removed it) | step 4 of "Run it" |
| the app says the issuer does not match | `TASKS_OIDC_ISSUER` differs from the realm issuer | use `http://localhost:8180/realms/tasksteams` exactly (not `127.0.0.1`, no trailing slash) |
| `GET /v1/me` answers 401 after signing in | the token has no `tasks-api` audience, or the backend's issuer differs | check the client's scope `tasks-api-audience` (chapter 03, step 1) and that backend and app use the same Keycloak port |
| the first click on the window does nothing | SDL ignores the click that only focuses the window | click again |
| after the browser login the page cannot connect to `127.0.0.1` | the app was closed or cancelled, or a firewall or proxy blocks loopback | keep the app waiting; allow the program on loopback |
| `Your session has ended. Sign in again.` after a long idle time | the refresh token was rejected (Keycloak session expired) | sign in again; tokens are memory-only by design |

## 8. Where to start

Read [chapter 01](tutorials/phase-1-setup/01-setup-and-window.md) first, then the [TDD](TDD.md) sections 3, 4 and 7 (about 25 minutes). Recommended background, not a gate: C 101 lessons 01 and 05 to 12, and the platform primers 01 to 04 (Git, HTTP, OpenAPI, OAuth). Other pages: [VERSIONS](VERSIONS.md) (pinned versions), [GLOSSARY](GLOSSARY.md).

## Known limits

1. Tokens are memory-only on purpose; production storage (Credential Manager, Keychain, Secret Service) is described in chapter 05, not built.
2. Nuklear draws its own widgets, so screen readers cannot see them (D-28): usable with keyboard and mouse, not accessible to blind users.
3. The Windows route is MSVC Build Tools. vcpkg with MinGW is untested.
4. The platform realm has `tasks-web` and `tasks-mobile` but no loopback client, so this capstone ships `keycloak/tasks-desktop-client.json` and you import it (step 4). The platform is not edited; adding the same client to the realm is a candidate for the platform v1.1 backlog (section 12.1 of its TDD).
5. Run on Windows 11 with MSVC against Keycloak 26.8.2 and backend-python: build, window, sign-in, listing, edit with `If-Match` and the 412 conflict view. Not run: Linux and macOS builds, the `asan` and `release` presets, `cmake --install` and CPack, refresh after five minutes, create, complete, delete and the `bob` 403 in the GUI, and the Go, ASP.NET and Rust backends.

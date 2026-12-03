# Troubleshooting

Find your symptom, apply the fix, then run the **check** to see that it worked. Everything here comes from what the Code101 lessons and capstones already teach. Messages are marked "typical message" because the exact text depends on your tool version.

**Read this first: most lessons are drafts.** Lessons marked `verified: not yet run` were written by reading the code and the official documentation; their expected output has not been captured. Only the 101 lessons of Python, C#, Web, Go, Rust, Docker and Databases, the platform capstone and the four backend capstones were run (see [VERIFIED.md](VERIFIED.md)). If your output differs, see [My output differs from the lesson](#my-output-differs-from-the-lesson).

Other pages: [START-HERE.md](START-HERE.md), [SETUP.md](SETUP.md), [CONTRIBUTING.md](../CONTRIBUTING.md).

## Contents

| Group | Entries |
|-------|---------|
| Tools and the terminal | [Command not found](#command-not-found-path-not-refreshed) (also: what a "tool not installed" report from the lab checker means, see [REQUIREMENTS](REQUIREMENTS.md#check-what-you-have)), [Python on Windows](#python-on-windows), [Scripts are disabled](#powershell-says-running-scripts-is-disabled), [Node and npm](#node-and-npm-versions), [npm install fails](#npm-install-fails), [C or C++ compiler](#c-or-c-compiler-not-found), [CMake and vcpkg](#cmake-or-vcpkg-cannot-find-a-package), [Flutter and Android](#flutter-doctor-and-the-android-emulator) |
| Ports and Docker | [Port in use](#port-already-in-use), [Docker not running](#docker-desktop-is-not-running-or-wsl-2-is-missing), [Compose cleanup](#clean-up-with-docker-compose), [.env missing](#env-is-missing) |
| Capstones | [Keycloak not ready](#keycloak-is-not-ready-or-the-realm-did-not-import), [CORS](#browser-cors-error), [401 or 403](#401-versus-403), [412 If-Match](#412-if-match-conflict), [Ollama](#ollama-server-is-not-running) |
| Files | [Line endings](#line-endings), [BOM](#bom-byte-order-mark-problems) |
| Anything else | [My output differs from the lesson](#my-output-differs-from-the-lesson) |

## Host ports used by the course

Two labs must not use the same port at the same time. Capstone backends all use 8000, so run one backend at a time.

| Host port | Used by |
|-----------|---------|
| 5432 | Postgres (Databases track labs and the capstone platform) |
| 8080 | Docker 101 sample web app |
| 8081 | Docker 101 second service |
| 5173 | Vite dev server (React) |
| 4200 | Angular dev server |
| 8000 | Capstone backends (one at a time, same contract) |
| 8180 | Keycloak (capstone platform; avoids 8080) |
| 11434 | Ollama (native, not Docker) |

---

## Tools and the terminal

### Command not found, PATH not refreshed

- **Symptom:** after installing a tool, the lesson command fails. Typical messages: PowerShell `The term 'node' is not recognized as the name of a cmdlet, function, script file, or operable program`; bash or zsh `command not found`.
- **Likely cause:** the terminal was opened before the install, so it still has the old list of folders to search (the PATH). Or the tool did not install.
- **Fix:**
  1. Close **every** terminal (and VS Code's terminal), then open a **new** one.
  2. Windows PowerShell: find out whether the command exists.

     ```powershell
     Get-Command node
     ```

     macOS and Linux:

     ```bash
     command -v node
     ```

  3. Still nothing on Windows: restart VS Code or sign out and in. As a last resort, rebuild the PATH in the current window only:

     ```powershell
     $env:Path = [Environment]::GetEnvironmentVariable('Path','Machine') + ';' + [Environment]::GetEnvironmentVariable('Path','User')
     ```

  4. Run the installer again and read its last screen for a PATH option.
- **Check:** `Get-Command node` prints a `CommandType`, `Name` and `Source` (Windows); `command -v node` prints a path (macOS and Linux); then `node --version` prints a version.

### Python on Windows

- **Symptom:** `python --version` opens the Microsoft Store, or prints `Python was not found` (typical message), or `python` is not recognised.
- **Likely cause:** python.org now ships the **Python install manager** (an MSIX package) instead of the old "Add to PATH" installer, and the Store shortcuts for `python.exe` can get in the way.
- **Fix:**
  1. Install the manager from <https://www.python.org/downloads/> and open a **new** terminal.
  2. Windows Settings > **Apps > Advanced app settings > App execution aliases**: turn off the `python.exe` entries labelled **App Installer**.
  3. The first `python` call may ask whether to install the latest Python; answer `Y`.
  4. The manager also provides `py`, which picks an installed Python: `py --version`, `py -m venv .venv`.
  5. macOS and Linux type `python3` where the course writes `python`. On Debian or Ubuntu: `sudo apt install python3 python3-venv`.
- **Check:** `python --version` (or `py --version`, or `python3 --version`) prints 3.12 or newer. More: <https://docs.python.org/3/using/windows.html#troubleshooting>.

### PowerShell says running scripts is disabled

- **Symptom:** typical message `... cannot be loaded because running scripts is disabled on this system`, for example for `.venv\Scripts\Activate.ps1`, `npm.ps1` or a lesson's `.ps1` file.
- **Likely cause:** the PowerShell **execution policy** blocks script files.
- **Fix** (pick one, smallest first):
  - Do not activate a virtual environment at all; call its Python by path, as the Python lessons do: `.\.venv\Scripts\python.exe script.py` and `.\.venv\Scripts\python.exe -m pip install -r requirements.txt`.
  - Angular and Node lessons: type `npm.cmd` and `npx.cmd` instead of `npm` and `npx`.
  - Run one script once without changing any setting: `powershell -ExecutionPolicy Bypass -File .\script.ps1`.
  - Allow scripts for your user only (do not change the machine policy): `Set-ExecutionPolicy -Scope CurrentUser RemoteSigned`.
- **Check:** `Get-ExecutionPolicy -List` shows `CurrentUser  RemoteSigned` if you used the last option; the script now runs. Read a script before you run it.

### Node and npm versions

- **Symptom:** `node --version` is older than the lesson asks, or an Angular or Vite command complains about the Node version (typical message).
- **Likely cause:** an old Node was installed earlier. The Angular 22 lessons accept Node `^22.22.3`, `^24.15.0` or `^26.0.0`; the course machine used 26.13.1 with npm 11.20.0.
- **Fix:** install the version the lesson names from <https://nodejs.org/en/download> (installer on Windows and macOS; the package-manager commands on that page for Linux), open a **new** terminal, then check again. If you manage versions with a tool such as nvm, switch to that version before you run the lesson.
- **Check:** `node --version` and `npm --version` print the numbers the lesson front matter asks for or newer.

### npm install fails

- **Symptom:** `npm install` stops with an error, or a later command says `'vite' is not recognized` (typical message) or `Could not read package.json` (`ENOENT`, typical message).
- **Likely cause:** (1) wrong folder, so there is no `package.json`; (2) `node_modules` was deleted or never installed; (3) no internet or a proxy; (4) PowerShell blocked `npm.ps1` (see above); (5) Node is too old.
- **Fix:**
  1. Check the folder: Windows `Get-Location`; macOS and Linux `pwd`; the folder must contain `package.json`. Use the `Set-Location` or `cd` line from the lesson.
  2. Run `npm install` again in that folder. The lessons keep `package-lock.json`; do not edit it by hand.
  3. A broken `node_modules`: delete only that folder and install again.

     ```powershell
     Remove-Item -Recurse -Force node_modules
     npm install
     ```

     ```bash
     rm -rf node_modules
     npm install
     ```

  4. Behind a company proxy, ask your IT team for the npm proxy settings; do not paste tokens into issues.
- **Check:** `npm install` ends with a summary such as `added NN packages` (typical message), a `node_modules` folder exists and `npm run dev` or `npm start` starts.

### C or C++ compiler not found

- **Symptom:** PowerShell `The term 'gcc' is not recognized...` (typical), or `cl` is not recognised, or CMake cannot find a compiler.
- **Likely cause:** the compiler is not on the PATH, the terminal was opened before the install, or on Windows with Microsoft Build Tools you are in a normal PowerShell and `cl` needs **Developer PowerShell for VS**.
- **Fix:**
  - Windows, MSYS2 route: install from <https://www.msys2.org/>, open **MSYS2 UCRT64** (for the C++ course) or follow the C lesson 01 PATH step, and install the toolchain with the command the lesson shows. Use `mingw32-make` instead of `make`. For C++ builds add `-G Ninja` to the first CMake command.
  - Windows, Microsoft route: install **Build Tools for Visual Studio** with the workload **Desktop development with C++**, then open **Developer PowerShell for VS** from the Start menu and type `cl`. CMake finds Visual Studio on its own from a normal PowerShell.
  - macOS: `xcode-select --install`.
  - Debian or Ubuntu: `sudo apt install build-essential cmake`.
  - Always open a **new** terminal after installing.
- **Check:** `gcc --version` or `g++ --version` (MSYS2, Linux), `clang++ --version` (macOS), or `cl` (Developer PowerShell for VS) prints a version; the C++ course needs g++ 11 or newer.

### CMake or vcpkg cannot find a package

- **Symptom:** typical messages `Could not find toolchain file: /scripts/buildsystems/vcpkg.cmake` (path begins with nothing), `Could not find a package configuration file provided by "SDL3"` (or Catch2, tl-expected), or `fatal error: ...h: No such file or directory`.
- **Likely cause:** `VCPKG_ROOT` is not set in this terminal, the configure ran without the preset, or an old `build` folder keeps a stale cache. The first `cmake --preset` compiles every dependency and takes a long time; later runs reuse the result.
- **Fix:**
  1. Set the variable. Windows PowerShell (stored for your user, then open a **new** terminal): `[Environment]::SetEnvironmentVariable('VCPKG_ROOT', "$HOME\vcpkg", 'User')`. macOS and Linux: `export VCPKG_ROOT="$HOME/vcpkg"` and add that line to `~/.bashrc` or `~/.zshrc`.
  2. Use a full `git clone` of vcpkg, not a shallow one and not the copy bundled with Visual Studio (it has no git history), because the baseline in `vcpkg.json` is a commit id that must exist in your copy.
  3. Always configure through the preset (`cmake --preset windows`, `linux`, `macos` or `default`, as the lesson says), then build with `cmake --build --preset <name>`.
  4. Stale cache: delete the `build` folder and run the preset again. Windows `Remove-Item -Recurse -Force build`; macOS and Linux `rm -rf build`. Run the preset again after you add a new test file, so CMake finds it.
  5. Linux: if vcpkg lists missing system packages (typically X11 or Wayland development packages and `pkg-config`), install what it lists and run the command again.
- **Check:** `echo $env:VCPKG_ROOT` (PowerShell) or `echo $VCPKG_ROOT` prints the vcpkg folder; the configure ends with `Build files have been written to: ...` (typical message).

### Flutter doctor and the Android emulator

- **Symptom:** `flutter doctor` shows a red `[✗]` line, `flutter devices` lists no Android device, or the app on the emulator cannot reach the backend or Keycloak.
- **Likely cause:** Android licences not accepted, command-line tools missing, emulator not started, or the wrong address. From an emulator `localhost` means the emulator itself; `10.0.2.2` is the alias for your computer.
- **Fix:**
  1. Read the red line; it names the missing piece. Accept licences: `flutter doctor --android-licenses` and answer `y`. For missing command-line tools repeat the Android Studio install step. Warnings for Chrome, Visual Studio or Xcode can be ignored for an Android-only course.
  2. Start the emulator from Android Studio (**Virtual Device Manager**, green play button) or connect a phone with USB debugging on, then `flutter devices`.
  3. Capstone apps: the **API** is reached at `http://10.0.2.2:8000` on the emulator. **Keycloak** must stay `http://localhost:8180` because the backends check the exact issuer, so reverse that port: `adb reverse tcp:8180 tcp:8180`. Never use `10.0.2.2` for Keycloak.
  4. USB phone: also `adb reverse tcp:8000 tcp:8000` and use `http://localhost:8000` (the alias does not exist on a real phone).
  5. Undo: `adb reverse --remove tcp:8180` (and `tcp:8000`), or `adb reverse --remove-all` when nobody else owns a mapping.
  6. Windows, project on another drive than `C:`: the Android build fails in a plugin with `Could not close incremental caches` (typical message). Kotlin cannot compare paths on two drives, and the pub cache (`C:\Users\<you>\AppData\Local\Pub\Cache`) holds the plugin sources. Put the cache on the project's drive: `[Environment]::SetEnvironmentVariable('PUB_CACHE', 'F:\pub-cache', 'User')` (use your drive), open a new terminal and run `flutter pub get` again.
- **Check:** `flutter doctor` shows green checks for Flutter and the Android toolchain; `flutter devices` lists the emulator or phone; the app's Settings "Test connection" reaches `/health` (Flutter and Kotlin capstones).

---

## Ports and Docker

### Port already in use

- **Symptom:** typical messages `Bind for 127.0.0.1:8080 failed: port is already allocated` (Docker), `Error: Port 5173 is already in use` (Vite), `port 4200 is already in use` (Angular) or `address already in use`.
- **Likely cause:** an earlier lab, container or dev server still runs, or another program owns the port. Capstone backends all use 8000, and Postgres on 5432 is shared by the Databases labs and the platform.
- **Fix:**
  1. Find who owns the port (use your port number).

     Windows PowerShell:

     ```powershell
     Get-NetTCPConnection -LocalPort 8000 -State Listen | Select-Object LocalAddress,LocalPort,OwningProcess
     Get-Process -Id <OwningProcess>
     ```

     macOS and Linux:

     ```bash
     lsof -iTCP:8000 -sTCP:LISTEN -P -n
     ```

  2. If it is a Docker container, list and stop **your own** lab from its own folder: `docker ps`, then `docker compose down -v --remove-orphans` (Databases labs: `down -v --remove-orphans` from that lab's code folder; platform: `docker compose -p platform down -v --remove-orphans`).
  3. If it is your own old dev server, press **Ctrl+C** in its terminal. Stop another program only if you know it is yours (`Stop-Process -Id <pid>` on Windows, `kill <pid>` on macOS and Linux).
  4. Docker 101 only: you may change the **host** number, for example 8080 to 8081, and leave the container port unchanged. The platform lets you set `POSTGRES_PORT=5433` in `.env`. Do not change the other course ports.
- **Check:** the `Get-NetTCPConnection` or `lsof` command prints nothing for that port, then the lesson's start command works.

### Docker Desktop is not running, or WSL 2 is missing

- **Symptom:** typical message `check if the path is correct and if the daemon is running`, `error during connect`, or `failed to connect to the docker API`. On a new Windows computer Docker Desktop asks for WSL 2.
- **Likely cause:** Docker Desktop is not started (the CLI has no engine to talk to), or WSL 2 is not installed.
- **Fix:**
  1. Start **Docker Desktop** and wait until it says **Engine running**. Use Linux containers, not Windows containers.
  2. Windows without WSL: in an **administrator** PowerShell run `wsl --install -d Ubuntu-26.04` and `wsl --update` (if that name is not offered, `wsl --list --online` shows the supported ones), restart if asked, then install Docker Desktop with the **WSL 2** option. Check `wsl --list --verbose`; the VERSION column must be `2` (`wsl --set-version <name> 2` if it says 1).
  3. Open a **new** terminal after installing Docker.
  4. Docker uses a lot of memory on Windows. To cap it, create `C:\Users\<you>\.wslconfig` (back up an existing one and keep its other settings):

     ```ini
     [wsl2]
     memory=8GB
     ```

     Quit Docker Desktop, run `wsl --shutdown`, start Docker Desktop again. Raise the number if builds end with `signal: killed` (typical message). Remove the line to undo.
  5. Ubuntu: `sudo systemctl start docker`. Inspect `docker context ls`; do not change a working context blindly.
- **Check:** `docker info` prints a `Server` section; `docker run hello-world` prints a greeting (Docker 101 lesson 01).

### Clean up with Docker Compose

- **Symptom:** leftover containers, volumes or networks; `name ... is already in use` (typical message); a database that keeps old data or an old password after you edit `.env`.
- **Likely cause:** a lab was stopped without `down`, or the data volume still exists. Postgres and Keycloak read their settings only when the volume is created.
- **Fix:** from the lesson's own folder (where `docker-compose.yml` is):

  ```powershell
  docker compose down -v --remove-orphans
  ```

  Capstones use a project name: `docker compose -p platform down -v --remove-orphans`. `-v` also deletes the lab's volumes (its data), so use it only for disposable lab data. For a leftover single container: `docker ps -a`, then `docker rm <name>` for your own container only.
- **Check:** `docker ps -a` and `docker volume ls` no longer list that lab; `docker compose ps` prints an empty list.

### A password in .env is empty or Keycloak will not start

**Symptom:** Keycloak restarts again and again with a message that the bootstrap admin password is not set, or a service starts with an empty password, although the value is in `.env`.

**Cause:** Docker Compose reads `$name` in a value as a variable and a space followed by `#` as the start of a comment. A password that starts with `$` becomes an empty string.

**Fix:** use values without `$`, `#`, quotes or spaces, or wrap the whole value in single quotes (`KEY='value'`), then run `docker compose up -d`. `docker compose config` prints the values Compose will really use.

### `.env` is missing

- **Symptom:** typical messages `The "POSTGRES_DB" variable is not set. Defaulting to a blank string.`, `env file ... .env not found`, or `The "TASKS_APP_PASSWORD" variable is not set`; the database does not start.
- **Likely cause:** packs ship `.env.example` only. `.env` is git-ignored and is never in a zip.
- **Fix:** copy the example in the folder that holds `docker-compose.yml`, and read it; the values are demo only.

  Windows PowerShell:

  ```powershell
  Copy-Item .env.example .env
  ```

  macOS and Linux:

  ```bash
  cp .env.example .env
  ```

  If you copied an old `.env` from an earlier chapter, copy the new example again. Never commit `.env`.
- **Check:** `docker compose config --quiet` prints nothing and no "variable is not set" warning appears on `docker compose up`.

---

## Capstones

### Keycloak is not ready, or the realm did not import

- **Symptom:** the conformance script prints `FAIL  keycloak discovery: Remote end closed connection without response` (typical message); sign-in fails; the Keycloak container exits at once; a change to the realm file has no effect; `FAIL  token for alice: 'sub'`.
- **Likely cause:** Keycloak takes a while on its first start; it imports the realm file **only when the realm does not exist yet**; an invalid JSON file or a taken port 8180 makes it stop.
- **Fix:**
  1. Start with `--wait`, in the folder that holds the platform `docker-compose.yml` (after `.env` is copied): `docker compose -p platform up -d --wait`.
  2. Read the log: `docker compose -p platform logs keycloak`.
  3. After you edit `keycloak/realm-tasksteams.json`, re-import by deleting the data: `docker compose -p platform down -v`, then `up -d --wait`.
  4. Keep the standard client scopes in the realm file; without them tokens have no `sub`.
  5. Port 8180 busy: see [Port already in use](#port-already-in-use).
  6. Five wrong passwords lock a test user for 60 seconds (brute-force protection); wait or use the demo password from the chapter.
- **Check:** `python scripts/conformance.py --infra-only` (from the platform folder) reports its 4 infrastructure checks as passed.

### Browser CORS error

- **Symptom:** the browser console says the request was blocked by CORS; the preflight answer is typically `400 Disallowed CORS origin` or has no `Access-Control-Allow-Origin` header.
- **Likely cause:** the page's **origin** (scheme, host and port) is not in the backend's allow-list. A different port is a different origin. The platform allows only `http://localhost:4200` (Angular) and `http://localhost:5173` (React); the nginx smoke port 8200 is deliberately not allowed.
- **Fix:** open the app from exactly one of those origins (for example stop `ng serve` and publish the container on 4200 or 5173). If you run your own client elsewhere, add the exact origin to the backend setting (`CORS_ORIGINS` in the Python, Go and Rust backends, `Cors:Origins` in ASP.NET): no trailing slash, no wildcard, then restart the backend. Do not widen the platform CORS to fix a wrong issuer.
- **Check:** the browser Network tab shows the preflight `OPTIONS` answered with an `Access-Control-Allow-Origin` that equals your page's origin, and the real request follows.

### 401 versus 403

- **Symptom:** the API answers `401` or `403` and the lesson expects success.
- **Likely cause:** they mean different things.
  - **401 Unauthorized:** no token, or an invalid one (wrong signature, `iss`, `aud` or expired). The problem-details answer carries `WWW-Authenticate: Bearer`. Sign in again; check you use the `tasks-api` audience and that the issuer is exactly `http://localhost:8180/realms/tasksteams`.
  - **403 Forbidden:** the token is valid, but your **scope and role** do not allow the action. Both are needed: for example bob has the `tasks:admin` scope but not the role `admin`, so he gets 403 on admin routes. Use a user with the right role (the chapter names the test users).
  - **404 where you expected 403:** a caller who is not a member of a team gets 404 for everything inside it, on purpose.
  - **429:** the rate limit; wait the number of seconds in the `Retry-After` header.
  - Backend in Docker answers 503 `The sign-in keys cannot be fetched right now.` (Python): `JWKS_URL` must use `http://keycloak:8080/...` inside the container, not `127.0.0.1`.
- **Fix:** decode the token header and payload of a failing request on a trusted local tool, or call `GET /v1/me` with the same token and read the problem-details `title` and `detail`.
- **Check:** `GET /v1/me` with a fresh token returns 200 and your roles and scopes; `python scripts/conformance.py` checks `401 without token` and `403 for member on admin route` pass.

### 412 If-Match conflict

- **Symptom:** an update answers `412 Precondition Failed` (problem details), or `428` when the header is missing.
- **Likely cause:** the resource has an `ETag` (a version). An update must send it back unchanged in `If-Match`. 412 means someone changed the resource after you read it, or you sent an old value; 428 means you sent no `If-Match`.
- **Fix:** read the resource again (`GET`), take the new `ETag` header value exactly as received (with its quotes), and send the change again with `If-Match: <that value>`. In the web and mobile apps choose the explicit conflict choice ("Use the server version" or "Apply my changes"); do not strip the header to get around it.
- **Check:** the update answers 200 and returns a new `ETag`; the conformance check `stale If-Match gives 412` passes against your backend.

### Ollama server is not running

- **Symptom:** typical messages `Cannot reach Ollama on 127.0.0.1:11434`, `connection refused`, `Request failed: fetch failed`.
- **Likely cause:** the client (`ollama` command) is installed, but the **server** is a separate process that is not running. Note that on Windows and macOS `ollama list`, `ps` and `run` may start the app themselves.
- **Fix:** first look, then start only if nothing answers (never start a second listener on the same port).

  Windows PowerShell:

  ```powershell
  Get-Process *ollama* -ErrorAction SilentlyContinue | Select-Object Name,Id
  Get-NetTCPConnection -LocalPort 11434 -State Listen -ErrorAction SilentlyContinue | Select-Object LocalAddress,LocalPort,OwningProcess
  Invoke-RestMethod -Uri http://127.0.0.1:11434/api/version -TimeoutSec 5
  ```

  macOS and Linux:

  ```bash
  lsof -iTCP:11434 -sTCP:LISTEN -P -n
  curl --fail --show-error --silent --max-time 5 http://127.0.0.1:11434/api/version
  ```

  If nothing answers, start the Ollama app, or in a dedicated terminal run `ollama serve` and leave it open (Ctrl+C stops it). Pull the model the lesson names with `ollama pull <model>`.
- **Check:** `/api/version` answers with a small JSON document containing the version.

---

## Files

### Line endings

- **Symptom:** a script copied from a lesson fails on Linux or inside a container (typical messages mention `\r` or `bad interpreter`), or Git shows every line of a file as changed.
- **Likely cause:** Windows editors save lines with CRLF; Linux tools expect LF. Git may also convert line endings depending on its settings.
- **Fix:** set the file to **LF** in your editor (VS Code: click `CRLF` in the status bar, choose `LF`). In a team keep a `.gitattributes` so everyone gets the same endings.
- **Check:** the script runs; `git diff` shows only your real changes.

### BOM (byte order mark) problems

- **Symptom:** a file that looks right fails (typical: a strange first character, a JSON parser error at position 0, or the static check flags a BOM). It often happens after creating a file with Windows PowerShell 5.1.
- **Likely cause:** Windows PowerShell 5.1 `Set-Content -Encoding utf8` writes a BOM. All Code101 files are **UTF-8 without BOM**.
- **Fix:** create and edit files in your editor. In VS Code click the encoding in the status bar, choose **Save with Encoding**, then **UTF-8** (not "UTF-8 with BOM"). In Notepad choose **UTF-8** when saving. In your own scripts use PowerShell 7 (`Set-Content` is BOM-less there) or `[IO.File]::WriteAllText($path, $text, (New-Object Text.UTF8Encoding($false)))`.
- **Check:** the first bytes are not `EF BB BF`. PowerShell: `Format-Hex .\file.json -Count 3`. macOS and Linux: `head -c 3 file.json | xxd`.

---

## My output differs from the lesson

- **Symptom:** the command works but the numbers, versions, ordering or wording differ from the lesson's expected output.
- **Likely cause:** the lesson is a **draft** (front matter `verified: not yet run`): the expected output was derived by reading the code and the official documentation. Differences in versions, timings, ids and paths are normal.
- **Fix:**
  1. Compare **meaning**, not every character. Version numbers, timestamps, ids, counts of downloaded packages and paths vary.
  2. **Trust your tool's real output.** If your result does what the step says it should, carry on.
  3. If an error is not explained under *Common mistakes* in the lesson, search this page, then report it with the [Lesson problem form](https://github.com/Uee03/Code101/issues/new?template=lesson-problem.yml): lesson path and step, operating system, tool versions, the exact command and the exact output.
  4. Ask a question in [Discussions](https://github.com/Uee03/Code101/discussions) if you are unsure whether it is a bug.
- **Check:** your report lets a stranger reproduce the problem; a maintainer can then fix the lesson and mark it verified after a real run.

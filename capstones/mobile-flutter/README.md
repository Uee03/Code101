# Mobile client in Flutter: Tasks and Teams

**Status: written, not yet run on a device.** The chapters and the source snapshots are complete; sign-in, offline use and accessibility have not been tried on an emulator or phone. Where this page shows output, it says "typical" unless the text is taken from the code.

## What you will build
An Android app (Flutter 3.50.1, Dart 3.14.0) for the "Tasks and Teams" platform: you sign in through the system browser with OpenID Connect (authorization code + PKCE), browse teams, projects and tasks, create and edit tasks and comments, and keep working offline (SQLite cache plus a queue of pending writes that syncs later). At the end you have a debug APK, a release bundle build, and an app that talks to one backend (ASP.NET, Python or Go) running on your computer. The specification is the [TDD](TDD.md); the shared API contract is the [platform TDD](../platform/TDD.md).

| Chapter | Tutorial | Folder inside `packs/mobile-flutter.zip` (`mobile-flutter/`) |
|---|---|---|
| 01 Setup and generated client | [Chapter 01](tutorials/phase-1-setup/01-setup.md) | `phase-1-setup/01-setup/` |
| 02 Auth (PKCE) and secure storage | [Chapter 02](tutorials/phase-2-auth/02-auth.md) | `phase-2-auth/02-auth/` |
| 03 Screens and state | [Chapter 03](tutorials/phase-3-screens/03-screens.md) | `phase-3-screens/03-screens/` |
| 04 Offline cache, sync and errors | [Chapter 04](tutorials/phase-4-offline/04-offline.md) | `phase-4-offline/04-offline/` |
| 05 Build, run and ship | [Chapter 05](tutorials/phase-5-ship/05-build-run-ship.md) | `phase-5-ship/05-build-run-ship/` |

**Diagram 1: Where the pieces run.** Open [diagrams/01-system-context-and-network.drawio](diagrams/01-system-context-and-network.drawio) (VS Code extension "Draw.io Integration", id `hediet.vscode-drawio`, or drag the file onto https://app.diagrams.net).

How to read it:
- Left grey box: the Android emulator (or a USB phone) with the app and the system browser. Right grey box: your computer with the backend (port 8000), Keycloak (port 8180) and PostgreSQL (port 5432), all started by one Docker Compose project.
- Solid arrow: the app reaches the backend at `http://10.0.2.2:8000`. `10.0.2.2` is a fixed address that the Android emulator maps to the loopback (`127.0.0.1`) of your computer ([Android emulator networking](https://developer.android.com/studio/run/emulator-networking)).
- Dashed arrows: Keycloak is reached as `http://localhost:8180` inside the phone, because `adb reverse tcp:8180 tcp:8180` forwards that port to your computer. Keycloak puts `localhost:8180` into every token as the issuer, so the address must not change to `10.0.2.2`.

## What to install
Do the rows in this order. "Check" commands run in a new terminal after the install (Windows: Windows PowerShell or PowerShell 7).

| # | Tool and version | Why | Windows 11 | macOS | Linux (Debian or Ubuntu) | Check and typical result | Download |
|---|---|---|---|---|---|---|---|
| 1 | Git, any current release | Flutter needs it | `winget install --id Git.Git -e` | `xcode-select --install` | `sudo apt-get install -y git` | `git --version` prints `git version 2.` and more | https://git-scm.com/downloads |
| 2 | Python 3.12 or newer | `tool/check_artifacts.py`, backend scripts | `winget install --id Python.Python.3.12 -e` | `brew install python` | `sudo apt-get install -y python3` | `python --version` prints `Python 3.12` or newer (macOS and Linux: `python3 --version`) | https://www.python.org/downloads/ |
| 3 | Docker Desktop (Compose v2) | Runs PostgreSQL, Keycloak and the backend | `winget install --id Docker.DockerDesktop -e` | `brew install --cask docker` | Docker Engine and the Compose plugin: https://docs.docker.com/engine/install/ | `docker --version` and `docker compose version` print versions; `docker info` prints a `Server:` section (if it prints an error, start Docker Desktop) | https://www.docker.com/products/docker-desktop/ |
| 4 | Android Studio (current stable) | Bundles the Java runtime (JBR), the SDK Manager and the emulator | `winget install --id Google.AndroidStudio -e` | `brew install --cask android-studio` | Download the `.tar.gz`, extract it, run `studio.sh` from its `bin` folder | The app starts and its Welcome screen opens | https://developer.android.com/studio |
| 5 | Android SDK pieces (next list) | Build the APK, run the emulator, `adb` | Android Studio, SDK Manager | same | same | `adb --version` after PATH step 7 prints `Android Debug Bridge version` | (inside Android Studio) |
| 6 | Flutter SDK 3.50.1 (Dart 3.14.0 inside) | Builds and runs the app | Unzip the 3.50.1 stable bundle (steps below) | Unzip the 3.50.1 bundle for your chip | Extract the 3.50.1 `.tar.xz` | `flutter --version` prints a first line like `Flutter 3.50.1 • channel stable` and a `Dart 3.14.0` line | https://docs.flutter.dev/install/archive |

**Windows only: Docker Desktop settings.** Start Docker Desktop once and accept the license. Open **Settings > General** and confirm **Use the WSL 2 based engine** is ticked (Docker installs WSL 2 on first start if needed; restart Windows if it asks). Docker needs about 4 GB of memory for this project (PostgreSQL, Keycloak, the API). WSL 2 takes memory from the Windows default; to cap it, create `%UserProfile%\.wslconfig` with the two lines `[wsl2]` and `memory=6GB`, then run `wsl --shutdown` and start Docker Desktop again. Docker Desktop must be running (whale icon steady) whenever you run the backend.

**Android Studio first start.** Choose **Standard** in the setup wizard and let it download the SDK. Then open **More Actions > SDK Manager** on the Welcome screen (or **Tools > SDK Manager** inside a project) and install exactly this:
1. Tab **SDK Platforms**: tick the row whose **API Level** is **36**. Click **Apply**, **OK**, wait, **Finish**.
2. Tab **SDK Tools**: tick **Show Package Details** (bottom right). Tick **Android SDK Build-Tools > 36.0.0**, **Android SDK Command-line Tools (latest)**, **Android Emulator**, **Android SDK Platform-Tools**, **CMake**, and **NDK (Side by side) > 28.2.13676358**. Click **Apply**, **OK**, wait, **Finish**. (SDK 37.x alone does not supply these; the build fails without platform 36 and that NDK.)
3. Note the **Android SDK Location** shown at the top of the SDK Manager (Windows default `C:\Users\<you>\AppData\Local\Android\Sdk`, macOS `~/Library/Android/sdk`, Linux `~/Android/Sdk`).

**Flutter SDK 3.50.1 (Windows, Windows PowerShell).** Download `flutter_windows_3.50.1-stable.zip` from the SDK archive page linked in the table (Windows list, stable channel). Then:

**Terminal: any folder, Windows PowerShell**
```powershell
New-Item -ItemType Directory -Force "$env:USERPROFILE\develop" | Out-Null
Expand-Archive -Path "$env:USERPROFILE\Downloads\flutter_windows_3.50.1-stable.zip" -DestinationPath "$env:USERPROFILE\develop"
```

Result: `%USERPROFILE%\develop\flutter\bin\flutter.bat` exists. If it does not, your antivirus quarantined it; trust the `develop` folder and extract again. Use a path without spaces and without admin rights, as here.

**Flutter SDK 3.50.1 (macOS and Linux).** Download the bundle for your chip or CPU from the same archive page (macOS list for Apple Silicon: `flutter_macos_arm64_3.50.1-stable.zip`; for an Intel Mac: `flutter_macos_3.50.1-stable.zip`; Linux: `flutter_linux_3.50.1-stable.tar.xz`) and extract it. In the macOS command below, use the file name you downloaded:

**Terminal: any folder, macOS**
```bash
mkdir -p ~/develop
unzip ~/Downloads/flutter_macos_arm64_3.50.1-stable.zip -d ~/develop/
```

**Terminal: any folder, Linux**
```bash
mkdir -p ~/develop
tar -xf ~/Downloads/flutter_linux_3.50.1-stable.tar.xz -C ~/develop/
```

**Put Flutter and `adb` on the PATH, and tell the tools where the Android SDK is.** The commands below assume the default SDK location you noted above; if yours differs, replace the `$sdk` value (Windows) or the `ANDROID_HOME` value (macOS and Linux).

**Terminal: any folder, Windows PowerShell** (changes only your user account; then close the terminal and open a new one)
```powershell
$sdk = "$env:LOCALAPPDATA\Android\Sdk"
[Environment]::SetEnvironmentVariable('ANDROID_HOME', $sdk, 'User')
$path = [Environment]::GetEnvironmentVariable('Path', 'User')
[Environment]::SetEnvironmentVariable('Path', "$path;$env:USERPROFILE\develop\flutter\bin;$sdk\platform-tools", 'User')
```

**Terminal: macOS (zsh; Linux: use `~/.bashrc` and `$HOME/Android/Sdk`)**
```bash
echo 'export ANDROID_HOME="$HOME/Library/Android/sdk"' >> ~/.zshrc
echo 'export PATH="$HOME/develop/flutter/bin:$ANDROID_HOME/platform-tools:$PATH"' >> ~/.zshrc
```
Open a new terminal afterwards.

**Accept the Android licenses and check the whole toolchain.** In a new terminal:

**Terminal: any folder, every OS**
```text
flutter doctor --android-licenses
flutter doctor -v
adb --version
```

1. `flutter doctor --android-licenses`: press `y` and Enter for each license. Typical last line: `All SDK package licenses accepted.`
2. `flutter doctor -v` must show a ticked **Flutter** line with `3.50.1`, a ticked **Android toolchain** line (Android SDK version 36.0.0) and a ticked **Android Studio** line. Warnings about Chrome (web), Visual Studio (Windows desktop) or Xcode do not matter for this Android-only app.
3. If `flutter doctor -v` shows a Java binary other than Android Studio's bundled JBR (for example JDK 25), Gradle can fail with `Unsupported class file major version`. Point Flutter at the JBR: Windows `flutter config --jdk-dir "C:\Program Files\Android\Android Studio\jbr"` (the folder that contains `bin\java.exe`), macOS `flutter config --jdk-dir "/Applications/Android Studio.app/Contents/jbr/Contents/Home"`. Run `flutter doctor -v` again.
4. `adb --version` prints `Android Debug Bridge version` and a version number.

**Create the emulator once.** Android Studio > **More Actions > Virtual Device Manager** (or **Tools > Device Manager**) > **Create Virtual Device** (`+`): form factor **Phone**, any phone definition, **Next**; pick a system image of API 36 whose name says **Google APIs** or **Google Play** (these include Chrome, which sign-in needs) and click its download icon if it has one; choose **x86 Images** on an Intel/AMD computer or **ARM Images** on Apple Silicon; **Next**, then under **Additional settings > Emulated Performance** pick a **Graphics acceleration** entry that mentions **Hardware**; **Finish**. The emulator needs hardware virtualization: turn it on in the BIOS/UEFI if the emulator refuses to start, and on Windows enable **Windows Hypervisor Platform** (Start > "Turn Windows features on or off"). Details: https://developer.android.com/studio/run/emulator-acceleration.

**A real phone instead (optional).** Enable **Developer options** and **USB debugging** ([how](https://developer.android.com/studio/debug/dev-options)), install your phone maker's USB driver on Windows, plug in the cable and accept the "Allow USB debugging" prompt on the phone. `adb devices` must then list the phone with the word `device`.

Everything above (every package, plugin and Docker image) is also listed in the generated [REQUIREMENTS.md](REQUIREMENTS.md).

## Get the code
The code needs the Code101 folder (it contains `README.md`, `capstones`, `packs`). Two equivalent ways; pick one and use it for the rest of this page:

- **Repository folder (default below).** The finished app is `capstones\mobile-flutter\source\phase-5-ship\05-build-run-ship\code`; the backend is `capstones\backend-python\source\phase-5-hardening\05-hardening\code`.
- **Zip packs.** `packs\mobile-flutter.zip` holds all five phases of the app and `packs\backend-python.zip` the backend. From the Code101 folder:

**Terminal: Code101 folder, Windows PowerShell**
```powershell
Expand-Archive -Path packs\mobile-flutter.zip -DestinationPath "$env:USERPROFILE\code101-packs"
Expand-Archive -Path packs\backend-python.zip -DestinationPath "$env:USERPROFILE\code101-packs"
```

**Terminal: Code101 folder, macOS and Linux**
```bash
mkdir -p ~/code101-packs
unzip packs/mobile-flutter.zip -d ~/code101-packs
unzip packs/backend-python.zip -d ~/code101-packs
```

Result: the app is `code101-packs\mobile-flutter\phase-5-ship\05-build-run-ship\code` and the backend is `code101-packs\backend-python\phase-5-hardening\05-hardening\code`. Each phase folder is a complete snapshot of the app at the end of that chapter; never mix folders of different phases.

## Configure
**The app** reads five public values at build time from a JSON file passed with `--dart-define-from-file`. Nothing in them is secret, and you do not change them for the emulator or the USB phone (use the file that matches your device).

| Key | `config/dev.json` (emulator) | `config/usb.json` (USB phone) | Change it? |
|---|---|---|---|
| `API_BASE_URL` | `http://10.0.2.2:8000` | `http://localhost:8000` | No. Only the API uses the `10.0.2.2` alias |
| `OIDC_ISSUER` | `http://localhost:8180/realms/tasksteams` | same | No. Must equal the `iss` claim of the tokens character for character |
| `OIDC_CLIENT_ID` | `tasks-mobile` | same | No. The client exists in the Keycloak realm file |
| `OIDC_REDIRECT_URI` | `com.code101.tasks:/oauth2redirect` | same | No. The realm allows exactly this value |
| `OIDC_LOGOUT_URI` | `com.code101.tasks:/logout` | same | No. The realm allows exactly this value |

`config/release.example.json` has the same keys with `https://...example.invalid` addresses; chapter 05 explains it. Chapter 01 shows every file in full with a line-by-line explanation.

**The backend** reads `.env`. Run step 2 of "Run it" creates it with the command below (the values are disposable fake credentials for your own computer; keep them as they are):

**Terminal: backend `code` folder, Windows PowerShell**
```powershell
Copy-Item .env.example .env
```

**Terminal: backend `code` folder, macOS and Linux**
```bash
cp .env.example .env
```

| Variable (in `.env`) | Default | Change it? |
|---|---|---|
| `POSTGRES_PORT` | `5432` | Only if another program uses port 5432; set another free number, nothing else in this page changes |
| `KEYCLOAK_PORT` | `8180` | No. The app and the token issuer use 8180 |
| `TOKEN_ISSUER` | `http://localhost:8180/realms/tasksteams` | No |
| the passwords (`POSTGRES_PASSWORD`, `KEYCLOAK_ADMIN_PASSWORD`, `TASKS_APP_PASSWORD`) | `..._local_only` | No (disposable; never reuse real passwords) |

The backend chapter (`capstones/backend-python`, chapter 05) shows `.env.example` and the Compose files in full. The app talks to the API on host port 8000, which the Compose override file fixes.

| Port | Used by | Find who uses it | If it is taken |
|---|---|---|---|
| 8000 | Backend API | Windows: `Get-NetTCPConnection -LocalPort 8000 \| Select-Object OwningProcess` then `Get-Process -Id <number>`; macOS and Linux: `lsof -i :8000` | Stop that program (the app is built for 8000) |
| 8180 | Keycloak | same with 8180 | Stop that program |
| 5432 | PostgreSQL | same with 5432 | Stop that program or set `POSTGRES_PORT` in `.env` |
| 5037 | `adb` server | `adb kill-server` | Run `adb kill-server`, then `adb start-server` |

## Run it
Use two terminals: **Terminal B** (backend, Docker) and **Terminal A** (app). Windows commands are PowerShell; macOS and Linux commands follow in the same block where they differ.

1. **Start Docker Desktop** (Windows and macOS) and wait until it says it is running. In a terminal: `docker info`. Result: a `Server:` section is printed (no connection error).
2. **Terminal B: start the backend.** From the Code101 folder:

**Terminal B: Code101 folder, Windows PowerShell**
```powershell
Set-Location capstones\backend-python\source\phase-5-hardening\05-hardening\code
Copy-Item .env.example .env
docker compose -p mobile-flutter up -d --build --wait
docker compose -p mobile-flutter ps
```

**Terminal B: Code101 folder, macOS and Linux**
```bash
cd capstones/backend-python/source/phase-5-hardening/05-hardening/code
cp .env.example .env
docker compose -p mobile-flutter up -d --build --wait
docker compose -p mobile-flutter ps
```

(With the zip packs, replace the first line with `Set-Location "$env:USERPROFILE\code101-packs\backend-python\phase-5-hardening\05-hardening\code"` or `cd ~/code101-packs/backend-python/phase-5-hardening/05-hardening/code`.) The first start builds the API image and pulls PostgreSQL and Keycloak; it takes about a minute or longer. `--wait` returns when the containers report healthy. Typical result of `ps`: three services (`db`, `keycloak`, `api`), each with a `healthy` status, and ports `127.0.0.1:5432->5432`, `127.0.0.1:8180->8080`, `127.0.0.1:8000->8000`.

3. **Terminal B: check the backend and Keycloak.**

**Terminal B: any folder, every OS** (Windows PowerShell 5.1 needs `curl.exe`, because `curl` is an alias of another command)
```text
curl.exe -s http://localhost:8000/health
curl.exe -s http://localhost:8180/realms/tasksteams/.well-known/openid-configuration
```
Results: the first prints `{"status":"ok","version":"...","database":"up"}`; the second prints JSON that contains `"issuer":"http://localhost:8180/realms/tasksteams"`. If Keycloak is not ready, wait 30 seconds and run it again.

4. **Terminal A: start the emulator.** In Android Studio open the Virtual Device Manager and press the **Run** triangle next to your device, or in a terminal run `flutter emulators` and then `flutter emulators --launch <emulator id from the list>`. Wait for the home screen. Check:

**Terminal A: any folder, every OS**
```text
adb devices
```
Result: a line such as `emulator-5554   device`. The word after the name must be `device` (not `offline` or `unauthorized`).

5. **Terminal A: forward Keycloak into the emulator.** Do this again every time the emulator or the USB cable restarts:

**Terminal A: any folder, every OS**
```text
adb reverse tcp:8180 tcp:8180
adb reverse --list
```
Result: the list contains `tcp:8180 tcp:8180`.

6. **Terminal A: open the app folder and build.** From the Code101 folder:

**Terminal A: Code101 folder, Windows PowerShell**
```powershell
Set-Location capstones\mobile-flutter\source\phase-5-ship\05-build-run-ship\code
flutter pub get
flutter analyze --no-pub
flutter run --dart-define-from-file=config/dev.json
```

**Terminal A: Code101 folder, macOS and Linux**
```bash
cd capstones/mobile-flutter/source/phase-5-ship/05-build-run-ship/code
flutter pub get
flutter analyze --no-pub
flutter run --dart-define-from-file=config/dev.json
```

(With the zip pack, the folder is `$env:USERPROFILE\code101-packs\mobile-flutter\phase-5-ship\05-build-run-ship\code`, macOS and Linux `~/code101-packs/mobile-flutter/phase-5-ship/05-build-run-ship/code`.) Results: `flutter pub get` ends with `Got dependencies!`; `flutter analyze --no-pub` ends with `No issues found!`; `flutter run` downloads Gradle and the Android build tools on the first run (up to 20 minutes), installs the app on the emulator and keeps running; the terminal shows the line `Flutter run key commands.` If two devices are connected, add `-d emulator-5554` (the name from `adb devices`).

7. **Sign in on the emulator.** The app opens on the Session check and then Login (S2). Tap **Sign in**. Chrome opens a Keycloak page for realm `tasksteams` (if Chrome shows a welcome screen, dismiss it). Enter user `carol` and password `carol-local-fake`. Chrome returns to the app, which shows **Teams** with **Mobile Team** and **Platform Team** (carol is a member of both). (The seed users are alice, bob and carol, passwords `alice-local-fake`, `bob-local-fake`, `carol-local-fake`.) You type the password in the browser only; the app never sees it.
8. **Try offline work.** On the emulator swipe down twice and switch on **Airplane mode**. Open Mobile Team, a project and a task, then **Edit** it and save: the offline banner shows the pending count. Switch Airplane mode off and tap **Sync now** in the banner; the pending count disappears. More device checks are in [MANUAL-CHECKLIST.md](MANUAL-CHECKLIST.md).

**USB phone instead of the emulator.** In step 5 also run `adb reverse tcp:8000 tcp:8000`, and in step 6 run `flutter run --dart-define-from-file=config/usb.json`. The phone's `localhost` then reaches both host services; `10.0.2.2` does not exist on a real phone.

**Another backend.** Stop the Python project (see "Stop and clean up"), start the ASP.NET or Go backend from its final-phase folder the same way (see its README), then in the app open **Settings**, choose the backend label, **Apply backend** and **Test connection**. All three use port 8000, so run one at a time. Changing the backend is refused while writes are pending.

## Check it works
| Check | Command or action | Expected result |
|---|---|---|
| Backend health | `curl.exe -s http://localhost:8000/health` | `"status":"ok"` and `"database":"up"` |
| Backend contract | In the backend folder: `python scripts/conformance.py` (macOS and Linux `python3`) | `18 passed, 0 failed` |
| App analyzes | In the app folder: `flutter analyze --no-pub` | `No issues found!` |
| Debug APK builds | `flutter build apk --debug --no-pub --dart-define-from-file=config/dev.json` | A line ending in `app-debug.apk` |
| APK manifest | `python tool/check_artifacts.py` (macOS and Linux `python3`) | `Debug APK: application id, redirect scheme and networkSecurityConfig present` |
| Sign-in | Step 7 above | Teams screen lists `Mobile Team` for carol |
| Connection | Settings > **Test connection** | The result mentions the database being up and the signed-in user |

## Stop and clean up
1. **Terminal A:** press `q` in the `flutter run` terminal. Then remove the forwarding and the app:

**Terminal A: any folder, every OS**
```text
adb reverse --remove-all
adb uninstall com.code101.tasks.flutter
```
2. **Emulator:** close its window, or in Android Studio's Device Manager press **Stop** for it. If you started `adb` yourself and nothing else uses it, `adb kill-server`.
3. **Terminal B: remove the backend containers, volumes, network and its image.** In the backend `code` folder:

**Terminal B: backend `code` folder, Windows PowerShell**
```powershell
docker compose -p mobile-flutter down -v --remove-orphans --rmi local
Remove-Item .env
```

**Terminal B: backend `code` folder, macOS and Linux**
```bash
docker compose -p mobile-flutter down -v --remove-orphans --rmi local
rm .env
```
Result: `docker ps -a` shows no `mobile-flutter` containers and `docker volume ls` shows no `mobile-flutter` volume. The `postgres` and `keycloak` base images stay as a cache; remove them with `docker image rm postgres:17-alpine quay.io/keycloak/keycloak:26.8.2` if you need the space.

## Troubleshooting
| Symptom (typical message) | Cause | Fix |
|---|---|---|
| `'flutter' is not recognized` / `command not found: flutter` | PATH not updated or old terminal | Redo the PATH step, open a new terminal, run `flutter --version` |
| `flutter doctor`: `cmdline-tools component is missing` or `Android license status unknown` | SDK Tools not installed or licenses not accepted | Install **Android SDK Command-line Tools (latest)** in SDK Manager, then `flutter doctor --android-licenses` |
| Build error about an NDK or platform 36 (`Android sdkmanager did not install NDK 28.2.13676358`) | Missing SDK pieces | SDK Manager > SDK Tools > Show Package Details > NDK 28.2.13676358; SDK Platforms > API 36 |
| `Unsupported class file major version` | Gradle runs on a newer JDK than it supports | `flutter config --jdk-dir` with Android Studio's `jbr` folder (see "What to install") |
| `Expected to find project root in current working directory.` | Wrong folder | `cd` to the folder that contains `pubspec.yaml` |
| `error during connect` / `Cannot connect to the Docker daemon` | Docker Desktop not running | Start Docker Desktop, wait, repeat `docker info` |
| `Bind for 127.0.0.1:8000 failed: port is already allocated` | Port in use (another backend project) | Stop the other program or run `docker compose -p <old project> down -v` for it; see the port table |
| `docker compose up --wait` times out or Keycloak `unhealthy` | Keycloak needs 30 to 90 seconds; low Docker memory | `docker compose -p mobile-flutter logs keycloak`; raise Docker memory to 4 GB or more; run `up` again |
| Chrome shows "This site can't be reached" for `localhost:8180` during sign-in | `adb reverse tcp:8180 tcp:8180` was not run since the emulator started | Run it again and tap Sign in again |
| App shows "Could not reach the server. Your saved data is kept." | Backend stopped, wrong define file, or USB phone without `adb reverse tcp:8000 tcp:8000` | Check step 3; emulator uses `config/dev.json`, USB phone `config/usb.json` plus the second reverse |
| Sign-in returns and Android asks which app to open | Two builds claim the scheme `com.code101.tasks` | `adb uninstall` the older build; keep one build installed |
| Everything is rejected with 401 after sign-in | Issuer mismatch (someone changed `OIDC_ISSUER` to `10.0.2.2`) | Restore `http://localhost:8180/realms/tasksteams` |
| Login screen appears again after a while | Access tokens last 5 minutes; the refresh token was revoked or expired | Sign in again; pending writes are kept |
| Emulator does not start or is extremely slow | Virtualization off | Enable it in the BIOS/UEFI and, on Windows, Windows Hypervisor Platform; see the Android link above |
| `./gradlew` fails with `\r` or `bad interpreter` on macOS or Linux | Windows line endings in `android/gradlew` | Extract the zip again with `unzip`, or run `sed -i 's/\r$//' android/gradlew` (macOS: `sed -i '' 's/\r$//' android/gradlew`) |
| CORS errors | Do not apply: a native app is not a browser | Ignore; CORS matters for the Angular and React clients |

## Where to start
Read [Chapter 01](tutorials/phase-1-setup/01-setup.md) first and follow the chapters in order. [VERSION-NOTES.md](VERSION-NOTES.md) lists the package pins and deviations from the TDD; [MANUAL-CHECKLIST.md](MANUAL-CHECKLIST.md) is the acceptance list to run on a device; [GLOSSARY.md](GLOSSARY.md) defines the terms. Chapter 05 covers the release bundle and private upload signing.

<!-- requirements-link -->
**What to install:** every tool, SDK, package and Docker image this capstone needs is listed in [REQUIREMENTS.md](REQUIREMENTS.md).

<!-- verify-status:start -->
> **Verification (generated from the verify record):** 0 of 5 labs pass, 5 not run yet. A lab counts as verified when its code ran in a clean folder and printed what the lesson shows. Live state: [VERIFY-STATUS](../../docs/VERIFY-STATUS.md).
<!-- verify-status:end -->

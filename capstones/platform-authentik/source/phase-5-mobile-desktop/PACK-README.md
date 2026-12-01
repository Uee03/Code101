# Platform identity with Authentik, phase 5: Mobile and desktop

The configuration for Flutter and Kotlin, the environment files for the C and C++ desktop apps, the desktop patches (discovery address, scope list, sign-out; shown in the lesson), and a checker for the four clients. The pack holds the whole project so far. Status: **written (not run)**.

| Folder | Chapter | Outcome |
|--------|---------|---------|
| `05-mobile-desktop-switch` | Mobile and desktop switch: Flutter, Kotlin, C and C++ | `check_native_config.py` passes for your client; a real sign-in with `adb reverse tcp:9000 tcp:9000` on an emulator |

## Prerequisites and extraction
- The stack of chapter 02, a backend with the settings of chapter 03 (mobile: ASP.NET, Python or Go), and your own **copy** of one of mobile-flutter, mobile-kotlin, desktop-c or desktop-cpp at the end of its sign-in phase.
- Extract the zip as in phase 1; open `05-mobile-desktop-switch/code`.

## Run
**Terminal (PowerShell; folder: `05-mobile-desktop-switch/code`)**
```powershell
python scripts/check_native_config.py flutter ..\..\..\..\mobile-flutter-copy
```
(Names: `flutter`, `kotlin`, `desktop-c`, `desktop-cpp`; use `python3` and `/` on macOS and Linux.) On an emulator run `adb reverse tcp:9000 tcp:9000` first. Desktop: dot-source `clients/desktop/set-env.ps1` (or `source clients/desktop/set-env.sh`) in the terminal that starts the app.

## Exercise
`exercise/starter/redirect_matcher.py` models Authentik's strict and regular-expression redirect matching (plain Python, no Docker).

## Safety and cleanup
Cleartext HTTP is allowed only in debug builds and only for `localhost`, `127.0.0.1` and `10.0.2.2`. The desktop patches touch the **copy** of your client, never the course repository.
```powershell
adb reverse --remove-all
docker compose -p platform-authentik down -v --remove-orphans
```

## For maintainers
`verify.json` repeats the identity checks and runs the exercise solution; the checker needs a client project and is not run by the verifier. Files of chapters 01 to 04 are in `skip_lesson_check`.

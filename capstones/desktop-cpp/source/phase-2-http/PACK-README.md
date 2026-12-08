# Desktop C++ phase 2: HTTP and JSON client

## Open
Extract `packs/desktop-cpp.zip` (this pack is the folder `desktop-cpp/phase-2-http/` inside it). Open `02-http-and-json-client/code`. The folder holds the whole project at the end of this chapter, not a patch.
Read `tutorials/phase-2-http/02-http-and-json-client.md` in the capstone repository.

## Prerequisites
Everything from phase 1, plus the platform and one backend running (capstone README, section "Run it", steps 1 and 2).
Check with `curl.exe http://localhost:8000/health` (Windows PowerShell; macOS and Linux `curl http://localhost:8000/health`).

## Commands
```powershell
cmake --preset windows
cmake --build --preset windows-debug
$env:SPDLOG_LEVEL = "debug"
.\build\windows\out\tasks_desktop.exe
```
Linux and macOS: the `linux` or `macos` presets. Settings: `API_BASE_URL` (default `http://localhost:8000`), `SPDLOG_LEVEL`.
The exercise is an overlay: copy `exercise/starter/src` or `exercise/solution/src` over `code/src`.

## Chapter
02. HTTP and JSON client, 90 minutes.

## Never ship
`build/`, `vcpkg_installed/`, `CMakeUserPresets.json`, log files, tokens.

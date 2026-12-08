# Desktop C phase 2: HTTP and JSON client

Tools to install and how to check them: `capstones/desktop-c/README.md`, section 1.

## Open
Extract `packs/desktop-c.zip` (this pack is the folder `desktop-c/phase-2-http-json/` inside it) and open `02-http-and-json/code` in your editor. It holds the whole app at the end of chapter 02
(chapter 01 plus the HTTP wrapper, JSON models, API functions, worker thread and the connection panel), not a patch.
Read `tutorials/phase-2-http-json/02-http-and-json.md` in the capstone repository (`capstones/desktop-c`).

## Prerequisites
Everything from phase 1 (compiler, CMake, vcpkg with `VCPKG_ROOT` set). For the manual check a running platform and one
backend on port 8000 (in the finished Python backend folder: copy `.env.example` to `.env`, then `docker compose up -d --build --wait`; see `capstones/desktop-c/README.md`, section 4). Without a backend
the window still starts and the buttons show a transport problem, which is a useful test too.

## Commands
From `02-http-and-json/code`:

```powershell
cmake --preset default
cmake --build --preset default
.\build\default\Debug\tasksteams.exe
```

Linux and macOS: `./build/default/tasksteams`. Exercise, in `exercise/starter` or `exercise/solution`: macOS and Linux `cc -std=c17 -Wall -Wextra -o exercise exercise.c`; Windows (Developer PowerShell for VS) `cl /W4 /std:c17 exercise.c`. Add the vcpkg baseline once with `vcpkg x-update-baseline --add-initial-baseline`
(chapter 01, step 2); the pack does not ship one.

## Chapter
02. HTTP and JSON, 150 minutes.

## Assets and secrets
No art assets. No secrets: this chapter sends no token. Never commit `build/`, `vcpkg_installed/` or any `.env` file.

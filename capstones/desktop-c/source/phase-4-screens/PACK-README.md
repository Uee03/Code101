# Desktop C phase 4: Screens and state

Tools to install and how to check them: `capstones/desktop-c/README.md`, section 1.

## Open
Extract `packs/desktop-c.zip` (this pack is the folder `desktop-c/phase-4-screens/` inside it) and open `04-screens-and-state/code` in your editor. It holds the whole app at the end of chapter 04
(chapters 01 to 03 plus the store's task operations and the three-column workspace), not a patch.
Read `tutorials/phase-4-screens/04-screens-and-state.md` in the capstone repository (`capstones/desktop-c`).

## Prerequisites
Everything from phases 1 to 3, including the imported Keycloak client `tasks-desktop` (`code/keycloak/tasks-desktop-client.json`)
and a running platform with one backend (Python, ASP.NET, Go or Rust; the desktop app has no Rust restriction).
Test users: alice (admin), bob and carol (members); the fake passwords are in `capstones/desktop-c/README.md`, section 3 (local practice only).

## Commands
From `04-screens-and-state/code`:

```powershell
cmake --preset default
cmake --build --preset default
.\build\default\Debug\tasksteams.exe
```

Linux and macOS: `./build/default/tasksteams`. Exercise: macOS and Linux `cc -std=c17 -Wall -Wextra -o exercise exercise.c`; Windows (Developer PowerShell for VS) `cl /W4 /std:c17 exercise.c`.
Clean up afterwards: close the window, then `docker compose down -v --remove-orphans --rmi local` in the backend folder you started.

## Chapter
04. Screens and state, 180 minutes.

## Assets and secrets
No art assets and no secrets. The Keycloak client file is public configuration. Never commit `build/`, `vcpkg_installed/`
or any `.env` file, and never paste tokens into a bug report.

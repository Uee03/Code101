# desktop-cpp state

Updated 2026-12-01 after a build-and-test run on Windows 11. The 2026-11-23 writing block had run nothing.

| Chapter | Title | Status | Requirements |
|---|---|---|---|
| 01 | Setup and window | verified 2026-12-01 (build, run, Quit by mouse and keyboard, exercise solution) | D-01 to D-03, D-25 (part) |
| 02 | HTTP and JSON client | builds; run with the backend stopped only; `verified: not yet run` | D-04 to D-06 |
| 03 | Auth with PKCE | builds; sign-in not run; `verified: not yet run` | D-07 to D-11, D-19/D-20 (part) |
| 04 | Screens, threading and state | builds; screens not run; `verified: not yet run` | D-12 to D-20, D-25 |
| 05 | Hardening and packaging | verified 2026-12-01 (20 tests, ASan, /analyze, ZIP, URL and TLS checks); sign-in and typing checks `[manual]` | D-21 to D-24, D-26, D-27 |

## Results of the 2026-12-01 run
Environment: Windows 11, MSVC 14.52.37025 (cl 19.52.37029), CMake 4.3.1, vcpkg tool 2026-09-26, baseline `9eec002df1cd109f8f104cd966a763daf9751489` (a `--filter=blob:none` clone worked), triplet `x64-windows-static-md`, Visual Studio generator. Shared PC, so times are upper bounds.
- **Builds:** phases 1 to 5 from clean copies, `/W4 /permissive-`, no warnings, no compile error (the cpr 1.14.2 headers matched the code). Ten exercise overlays (five starters, five solutions) build; the chapter 05 starter fails seven checks by design (23 tests), the solution passes 23 of 23. Timings: whole dependency set about 18 minutes cold (OpenSSL 10 min, curl 1.2, SDL3 1.2, Catch2 1, cpr 0.6); chapter 01 set about 2 to 3 minutes; restored from the binary cache 13 to 16 seconds; builds 5 to 24 seconds.
- **Tests:** `ctest --preset windows` 20 of 20 (95 assertions). Under `/fsanitize=address` 20 of 20, no report; MSVC ASan has no leak detection on Windows. `/analyze`: six C6262 notes (TaskForm, 41 KB stack temporaries), nothing else.
- **App runs:** every phase opens a window titled "Tasks and Teams" and exits with code 0 after close; Quit click and Tab+Enter work (phase 1); Escape does nothing; the ASan build starts and closes cleanly; the packaged ZIP (3.9 MB) runs; only system DLLs plus the Visual C++ runtime are needed. `API_BASE_URL=http://api.example.com` gives exit code 2 and no window.
- **Transport checks** (probe program, not shipped): connection refused, 10 s timeout, 302 not followed, 5 MiB body refused, bad certificates refused (`SEC_E_UNTRUSTED_ROOT`, `SEC_E_CERT_EXPIRED`, `SEC_E_WRONG_PRINCIPAL`), valid TLS accepted.

## Defects fixed in this run
| Category | Fix |
|---|---|
| Code (D-06) | `Health` accepted a non-string or missing `status` as an empty string; now `json.at("status")` throws into a `Parse` problem (Models.hpp in phases 2 to 5, lesson 02, one extra check in `tests/test_api.cpp` and lesson 05) |
| Lesson text (wrong) | chapter 01 common mistakes: the missing-backend-feature error is a compile error `C1083`, not a link error; real texts for missing `VCPKG_ROOT` and an unknown baseline; chapter 02: a refused connection does not freeze the window, only a silent host does; chapter 05: "the other 18 pass" is 19 |
| Lesson text (missing) | real outputs, honest times, console behaviour, keyboard check, exercise results, TLS/cap/redirect/timeout checks, ASan and analyser recipe, ZIP layout (a top folder) |
| Draft notices | removed from chapters 01 and 05 only (done by hand: `scripts/add_draft_notice.py --remove` touches every track) |

## Not done (needs a person or free ports)
- **Backend and Keycloak run.** The shared platform ports (8000, 8180, lock `tasksteams`) were held by another run for the whole session, so nothing was started against Keycloak. A harness (real `Session`, `ApiClient`, `Controller` with a script playing the browser) was written in scratch but never ran; it is not shipped. Open: partial import of `keycloak/tasks-desktop-client.json`, the loopback port rule, sign-in and refresh, the 412/422/401 paths, the probe buttons against a backend, screens in chapter 04, log has no token, close during a request.
- Display scales other than 100%, Linux and macOS presets (`not run on this OS`), `ctest`/ASan on other compilers.
- Chapters 02, 03 and 04 are therefore still `verified: not yet run`; their draft notices stay.

## Platform findings
None new. The existing note stands: the realm file has no `tasks-desktop` client (backlog for contract v1.1).

## Older notes (2026-11-23, kept for history)

Every chapter front matter is exactly `verified: not yet run`. Every phase has a complete snapshot (`code`), exercise overlays, `verify.json` and a `PACK-README.md`.

## Not done (needs an authorised run)
- Compile all five snapshots; expect small API or syntax fixes. The lessons were typed from the files, so a fix must be applied to the file and the lesson text together.
- `python scripts/verify_labs.py --static capstones/desktop-cpp` (expected to flag unchanged files that a lesson only lists by reference, by design of this capstone) and `python scripts/build_packs.py desktop-cpp`.
- Manual: import the Keycloak client, sign in, create, edit, conflict, delete, close during a request, the log has no token.
- Confirm the Keycloak loopback port rule; if it fails, register a fixed port (TDD section 12).
- `ctest` and `cpack` presets, Linux and macOS presets (only Windows commands are in `verify.json`).

## Platform backlog found while writing
Add the public client `tasks-desktop` (redirect `http://127.0.0.1/callback`) to `realm-tasksteams.json` in contract v1.1. The platform and other capstones were not edited.

## Decisions
- Header-only where small; a static `tasks_core` library for everything testable without a window.
- OpenSSL only for SHA-256 and random bytes; cpp-httplib only for the loopback listener.
- SDL_OpenURL runs on the UI thread (SDL requirement), so the session's browser opener posts to the UI queue.
- In-memory tokens only; the production note names the OS secret stores.
- Lessons list unchanged files instead of repeating them (allowed: "refer to previous steps only when genuinely identical"); packs contain every file.

## Fixes from the C++ 201 quality pass (2026-12-01, not run)
- Every CMakeLists.txt now quotes the warning generator expressions and separates flags with semicolons (an unquoted expression with spaces is split into separate arguments); the five chapters show the same text.
- Platform.hpp (all five phase snapshots and chapter 01): displayScale() uses SDL_GetDisplayContentScale(SDL_GetDisplayForWindow(...)) instead of SDL_GetWindowDisplayScale (which also multiplies in the pixel density), and endFrame calls SDL_SetRenderScale with DisplayFramebufferScale, as in the Dear ImGui SDL3 renderer example.
- VERSIONS.md now lists the versions at the baseline commit (imgui 1.92.9, sdl3 3.4.18, cpr 1.14.2) instead of master. The code was written against newer cpr headers: check the first build for API differences.

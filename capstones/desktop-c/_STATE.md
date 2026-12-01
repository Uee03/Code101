# Desktop C state

Last updated: 2026-12-01. First real run (build and partial run) on Windows 11 by an authorised agent; the repo-wide "do not run" rule did not apply to this capstone.

Environment: Windows 11, MSVC 19.52.37029 (Visual Studio 18 Build Tools), CMake 4.3.1 (Visual Studio 18 2026 generator), vcpkg tool 2026-11-30 and baseline `ed403b337098c6dab8fbdf4dfdba9ec89612eb27`, SDL3 3.4.20, OpenSSL 3.6.5, Nuklear v4.13.4; platform stack from backend-python phase 5 with Keycloak 26.8.2 (Keycloak on port 8190 because another project held 8180; `TASKS_OIDC_ISSUER` pointed at it). Docker project `c101c-desktop`, removed with `down -v --remove-orphans --rmi local`; nothing left behind.

| Item | Status | Notes |
|---|---|---|
| Build, phases 1 to 5, `cmake --preset default` + `cmake --build --preset default` | **passed** | `/W4`: no warning in `src/`; one harmless `D9025` line for `nk_impl.c`. First configure (vcpkg builds zlib, cJSON, curl, OpenSSL, SDL3) about 22 min; later configure about 12 s; build 3 s (phase 1) to about 20 s (phase 5 incl. configure) |
| Run, phases 1 to 5 | **passed** | window opens, draws, closes with `WM_CLOSE`, exit code 0; phase 5 prints `allocations outstanding: 0` |
| Phase 5 against real services | **partly passed** | PKCE sign-in as alice through Keycloak (script played the browser), token 200, `/v1/me`, teams, projects, tasks listed; edit with `If-Match` changed only the title (checked via API); real 412 and the conflict view; leak count 0 at exit |
| Keycloak client `tasks-desktop-client.json` | **passed** | imported unchanged through the admin REST API (201); redirect `http://127.0.0.1/*` accepted for ephemeral ports. Admin-console import dialog not clicked |
| 01 Setup and window | **verified** (app) | `verified:` set; exercise `join_path` not run |
| 02 HTTP and JSON client | not yet run | built and launched; buttons not clicked; exercise not run |
| 03 Auth: PKCE | not yet run | phase-3 snapshot built and launched only; the same auth code passed in phase 5; refresh, sign-out, state mismatch not run |
| 04 Screens and state | not yet run | list, edit, 412 passed in the phase-5 build; create/double-click, validation, complete, delete, bob 403, Load more, filter not run |
| 05 Hardening and packaging | not yet run | debug build and leak report only; `asan`, `release`, `/analyze`, install, CPack not run |
| Exercises (5) | not run | no gcc on this machine; not tried with `cl` |
| Unit tests / CTest | none shipped | recommended next step: a `tests/` target for `util`, `http` URL policy, `pkce` (RFC 7636 vector), `model` parsing |
| Learner walk-through (chapters followed literally in a fresh folder) | not done | the owner stopped testing; chapters 02 to 05 text was only corrected where a real run contradicted it |
| Linux and macOS | not run on this OS | |

## Defects found and fixed (by category)
- **Runtime (1):** `%zu` in `nk_labelf` (`ui_work.c`, phases 4 and 5): Nuklear's own `printf` has no `z` modifier and asserted `specifier is not supported!` in debug builds the moment a project with tasks was opened. Now `%lu` with a cast.
- **UX (2):** the conflict panel was the last thing in the form and fell below the fold behind the problem panel; it is now the first block of the form (`ui_work.c`, phases 4 and 5). Task toolbar and columns now use ratios `{0.38, 0.29, 0.29}` and `{0.54, 0.26, 0.20}` so `all statuses` and `in_progress` are no longer clipped or overlapped (tested at 1280 px wide; the shipped window is 1100 px, not re-tested).
- **Documentation (4):** version/exit-code/timing facts from the real run replaced "typical" wording in chapter 01 and added "What was really run" sections to chapters 02 to 05; TDD said the form opens with `GET /v1/tasks/{id}` but the code uses the list item and calls it only after a 412 (TDD corrected); README, VERSIONS and the readiness notes brought up to date.
- **Build (0 errors):** nothing needed fixing to compile; the CMake `D9025` line is documented, not removed.

## Findings not applied to the shipped code (candidates for the next pass)
1. SDL ignores the click that only focuses the window (`SDL_HINT_MOUSE_FOCUS_CLICKTHROUGH` would change that); documented in chapter 01 Common mistakes.
2. A `TASKS_NO_BROWSER=1` mode that prints the sign-in address instead of `SDL_OpenURL` made scripted tests possible (the test builds used a local patch of `config.h/c` and `store.c`: field `no_browser`, helper `open_sign_in`); not shipped. The waiting screen already offers "Copy the sign-in address".
3. Nuklear has no Tab/Enter keyboard navigation for buttons; keyboard use is limited to the text fields (D-28 stays "known limit").
4. The loopback success page says "Sign-in finished" even if `state` did not match; a neutral wording would be better.
5. CMake could drop the `D9025` warning by listing our sources in `TS_SOURCES` and setting `/W4` per source (tested in phase 5 only; not applied to the lessons).
6. Exercises' `verify.json` need `gcc`; on Windows with MSVC use `cl /W4 /std:c17 exercise.c`. `verify.json` files were not changed.

## Platform findings (platform files were not edited)
1. The realm has no `tasks-desktop` client (known): the capstone's import file works unchanged; adding it to `realm-tasksteams.json` is still recommended for the v1.1 backlog.
2. `docker compose down` by another project can remove same-named containers: during the run the Keycloak container of this stack disappeared once (another agent or project on the shared machine) and had to be recreated and the client re-imported. A fixed `tasksteams-net` network name and fixed host ports 8000/8180/5432 make parallel capstone runs fragile; the `stack_lock` only helps if every run uses it.
3. Port 8180 was held by an unrelated project (`quicksummary`); the platform compose honours `KEYCLOAK_PORT`, which is how this run avoided it.

## Test tooling (scratch, deleted)
Python scripts drove the real window with real mouse and keyboard events (topmost window, `SendInput`), took `PrintWindow` screenshots, played the browser (GET authorization address, POST the Keycloak login form, GET the loopback callback) and checked results through the API with the realm's `tasks-smoke` client. A final scripted run of create/validate/complete/delete failed on input-focus flakiness (a shared desktop), not on an app error that was identified; those steps remain untested.

Tracking files owned by this capstone: `_BRIEF.md`, `_STATE.md`, `GLOSSARY.md`, `VERSIONS.md`.

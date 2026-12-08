# C 201 state

Last updated: 2026-12-01 (after the technical review pass). **11 lessons written (not run), three phases.**

Nothing was compiled, built, run, installed, tested or checked while writing this level (writing-brief rule: no execution of any kind, not even `verify_labs.py --static` or `build_packs.py`). Official docs were read (SDL3 wiki, clang-tidy, cppcheck, Microsoft ASan, capstone `desktop-c` files) and expected outputs were derived by reading the code. Every lesson carries the draft notice and `verified: not yet run`. C 101 verification claims are unchanged (see `_STATE-101.md`).

| Lesson | Phase | Status | Verified |
|---|---|---|---|
| [01 Dynamic arrays and linked lists](201-hero-to-super-hero/phase-1-data-and-errors/01-dynamic-arrays-and-lists.md) | phase-1-data-and-errors | written (not run) | not yet run |
| [02 Hash tables](201-hero-to-super-hero/phase-1-data-and-errors/02-hash-tables.md) | phase-1-data-and-errors | written (not run) | not yet run |
| [03 Error-handling patterns](201-hero-to-super-hero/phase-1-data-and-errors/03-error-handling-patterns.md) | phase-1-data-and-errors | written (not run) | not yet run |
| [04 Modules and opaque types](201-hero-to-super-hero/phase-2-safety-and-tools/04-modules-and-opaque-types.md) | phase-2-safety-and-tools | written (not run) | not yet run |
| [05 Undefined behavior](201-hero-to-super-hero/phase-2-safety-and-tools/05-undefined-behavior.md) | phase-2-safety-and-tools | written (not run) | not yet run |
| [06 Sanitizers and Valgrind](201-hero-to-super-hero/phase-2-safety-and-tools/06-sanitizers-and-valgrind.md) | phase-2-safety-and-tools | written (not run) | not yet run |
| [07 Unit testing with a tiny harness](201-hero-to-super-hero/phase-2-safety-and-tools/07-unit-testing-with-a-tiny-harness.md) | phase-2-safety-and-tools | written (not run) | not yet run |
| [08 Static analysis and warnings](201-hero-to-super-hero/phase-2-safety-and-tools/08-static-analysis-and-warnings.md) | phase-2-safety-and-tools | written (not run) | not yet run |
| [09 File formats](201-hero-to-super-hero/phase-3-desktop/09-file-formats.md) | phase-3-desktop | written (not run) | not yet run |
| [10 A window and an event loop with SDL3](201-hero-to-super-hero/phase-3-desktop/10-window-and-event-loop-sdl3.md) | phase-3-desktop | written (not run) | not yet run |
| [11 Project: Dot Pad](201-hero-to-super-hero/phase-3-desktop/11-project-dot-pad.md) | phase-3-desktop | written (not run) | not yet run |

Plan and decisions: [_BRIEF-201.md](_BRIEF-201.md). Level 101: [_BRIEF-101.md](_BRIEF-101.md), [_STATE-101.md](_STATE-101.md).

## Known risks and first things to check on a real run
Ordered by how likely they are to fail. Fix the code or the lesson text, then replace every "typical" with the real text.
1. **SDL3 and vcpkg (lessons 10, 11).** Unverified: that `find_package(SDL3 CONFIG)` and `SDL3::SDL3` resolve with the vcpkg port; the build time of SDL3 and the Linux system-package list; the output folder of the program (`build/default/Debug/` for the Visual Studio generator, `build/default/` otherwise); that `SDL_RenderDebugText` honours `SDL_SetRenderScale` (lesson text says text is drawn at twice the size); the position of the text lines at scale 2 (three or four lines at y = 4, 16, 28, 40); `SDLK_C`, `SDLK_S`, `SDLK_L` key names; that `SDL_EVENT_WINDOW_EXPOSED` and `SDL_EVENT_WINDOW_PIXEL_SIZE_CHANGED` are enough to redraw after uncovering and resizing; mouse coordinates after `SDL_ConvertEventToRenderCoordinates` on a scaled display. The exact numbers of the "Run it" sequence (cursor 400,300; 460,300) assume an 800 by 600 window at 100% scaling.
2. **MSVC AddressSanitizer preset (lessons 06, 11).** The `/RTC` removal, `/INCREMENTAL:NO`, the need for the AddressSanitizer component and the Developer PowerShell are from the Microsoft documentation and the capstone, not run. UBSan and LeakSanitizer do not exist for MSVC; lesson text says so.
3. **Sanitizer, Valgrind, analyser and CTest output** is always labelled "typical": report layouts follow the tools' documentation, but line numbers (they were taken from `bugs.c` as written: allocation 20/30, write 35, read 49, uninitialised 66, overflow 85), columns, addresses, check names and counts differ by version. `clang-analyzer-security.insecureAPI.strcpy` and `clang-analyzer-unix.Stream` names need confirming; `cert-err33-c` and `bugprone-sizeof-expression` were read in the clang-tidy docs.
4. **Lesson 06 behaviour of the "bug zoo" without tools**: `double-free` normally aborts in glibc; `uninitialized` prints `small` or `big`; the plain `leak` and `ok` outputs are the only ones the verifier checks. gcc may turn some bugs into warnings or optimise them differently at `-O1`.
5. **Lesson 08 warnings.** The four gcc warnings named should appear with `-Wall -Wextra` on gcc 11+; `-Wimplicit-fallthrough` is not part of clang's `-Wextra`. The output `byte 9 after wipe: o` assumes `sizeof(char *)` of 4 or 8.
6. **Lesson 09 platform assumptions.** `host byte order: little` (every desktop CPU); `in-memory Score: 24 bytes`; the file sizes 76 and 70; `fseek`/`ftell` size on binary files; `unsigned long long` with `%llu` in `sscanf` on MinGW/MSVC; `strtol`'s 32-bit `long` on Windows (lesson 03 and 07 text mention it).
7. **Lesson 03 and 07 edge cases**: `str_to_int("3000000000")` is rejected on both LP64 (range check) and Windows (`ERANGE`); `strerror` text and `errno` value 2 for the missing file go to the error stream and are labelled typical.
8. **`-Wpedantic` and friends.** Possible stray warnings: `isfinite`/`math.h` with `-Wpedantic` (lesson 04), unused-parameter in starters (they use `(void)` casts), `static` header counters in `minitest.h` if a file never calls `mt_summary`, `_Static_assert` on very old compilers.
9. **Makefile tabs (lesson 06)**: the file has real Tab characters; check after any editor save. **Windows without WSL**: lesson 06 can only show MSVC ASan; Valgrind and UBSan need WSL or Linux.
10. **Static check not run.** The rule "every non-blank line of every file in `code/` appears in the lesson text" was followed by copying and was re-checked in the review pass with a read-only line-presence comparison (no `verify_labs.py`): no missing lines in any of the 11 lessons. That comparison ignores order and blank lines, so still run `python scripts\verify_labs.py --static c/201` first when checks are allowed. The `.clang-tidy` and `.gitignore` dotfiles may be skipped by the checker's extension filter.
11. **Review pass 2026-12-01 (reading only, nothing run).** Fixed: capstone links (five `../` became four; they pointed outside the repository), unreproducible or inaccurate Common-mistakes rows (lessons 02, 03, 05, 10), unanswerable predict and recap questions (lessons 04, 10), forward references to a non-existent C 301 (lessons 04, 05, 11, README keeps "planned"), a wrong contrast figure (lesson 10: yellow on black is 19.6:1, not "20:1 or more"), the MSVC route of lesson 06 (run commands and which of the seven bugs MSVC ASan can see), and the explicit Developer PowerShell requirement for the `asan` preset on Windows (lesson 11). Still unverified and worth a real run: (a) gcc may print a UBSan `index 4 out of bounds` line before the ASan stack-overflow report (lesson 06 says "may"); (b) MSVC ASan needs its runtime DLL on `PATH`, which only the Developer PowerShell guarantees; (c) the second vcpkg install for `build/asan` and how fast the binary cache makes it; (d) the `LeakSanitizer` ptrace message in the lesson 06 Common-mistakes table is typical text and the WSL 2 fix is untested; (e) the `#actual` text and enum numbers in the lesson 11 "read-only folder" row (6 and 7) assume the enum order shown; (f) high-DPI Windows scaling: the window may not be 800 by 600 pixels, so `cursor 400,300` holds only at 100% scaling.

## To do when checks are allowed
- `python scripts\verify_labs.py --static c/201-hero-to-super-hero`, then `python scripts\verify_labs.py c/201-hero-to-super-hero/phase-1` and `phase-2` on a machine with gcc (the lesson 06 Makefile and sanitizer parts are not in `verify.json`); lessons 10 and 11 need `cmake`, vcpkg and a long first build, so run them last and alone (filter `10-window` and `11-project`).
- Capture the real output of every row marked "typical", replace it, then remove the draft notice (`python scripts\add_draft_notice.py --remove`) and set `verified:`.
- Walk lessons 10 and 11 on Windows (MSVC), macOS and Linux; confirm vcpkg's Linux package list and SDL3 versions; take real screenshots only if the owner wants them.
- Beginner/intermediate/senior walk-throughs of 201 (intermediate persona first).
- Build packs: `python scripts\build_packs.py c` (not run; one project zip, `packs/c.zip`).

## Decisions
- 11 lessons, not 10: sanitizers and Valgrind (06) are separate from undefined behavior (05) because the tool commands need their own space; hash tables (02) are separate from the list lesson (01).
- The exercises are single standard-library files so they never need SDL, vcpkg or CMake; the SDL and CMake work is in `code/`.
- Lesson 10's model (`board.c`) and lesson 11's model (`dotpad.c`) are deliberately similar: lesson 11 shows the same program grown into a real module with growth, a file format and tests.
- No tests for the SDL window itself; the model is tested without SDL. A scripted-event exercise (lesson 10) rehearses the loop.
- Win32 is a note, not a lesson: the course targets one portable API, and the capstone is SDL3.

# Practice capstone: Fieldnotes Library (C++ desktop app)

| Field | Value |
|-------|-------|
| Id | P09-cpp-desktop-app |
| Level | 201 to 301 |
| Sprint length | 6 weeks, 12 hours per week, 72 hours in total (the hours in section 11 add up to 72) |
| Prerequisites | C++ 101 (all lessons, especially [09 classes and RAII](../../../tutorials/cpp/101-zero-to-hero/phase-3-real-programs/09-classes-and-raii.md) and [11 files and errors](../../../tutorials/cpp/101-zero-to-hero/phase-3-real-programs/11-files-and-errors.md)); C++ 201 lessons [06 errors and expected](../../../tutorials/cpp/201-hero-to-super-hero/phase-2-tools-and-quality/06-errors-exceptions-and-expected.md), [07 vcpkg and CMake presets](../../../tutorials/cpp/201-hero-to-super-hero/phase-2-tools-and-quality/07-vcpkg-and-cmake-presets.md), [08 unit tests and sanitizers](../../../tutorials/cpp/201-hero-to-super-hero/phase-2-tools-and-quality/08-unit-tests-and-sanitizers.md), [09 SQLite from C++](../../../tutorials/cpp/201-hero-to-super-hero/phase-3-desktop-and-data/09-sqlite-from-cpp.md), [10 desktop window with Dear ImGui](../../../tutorials/cpp/201-hero-to-super-hero/phase-3-desktop-and-data/10-desktop-window-imgui.md), [11 project Pocket Notes](../../../tutorials/cpp/201-hero-to-super-hero/phase-3-desktop-and-data/11-project-pocket-notes.md); C++ 301 lessons [04 threads](../../../tutorials/cpp/301-super-hero-to-legendary/phase-2-concurrency-and-performance/04-threads-and-synchronisation.md) and [08 enforcement and hardening](../../../tutorials/cpp/301-super-hero-to-legendary/phase-3-interop-and-production/08-enforcement-hardening-and-fuzzing.md); Databases 101 lessons 06, 09, 10, 11 |
| Stack (fixed) | C++20, MSVC, CMake 3.28 or newer, vcpkg baseline `9eec002df1cd109f8f104cd966a763daf9751489` (release 2026.10.16), SDL3 3.4.18, Dear ImGui 1.92.9, SQLite 3.53.4 with FTS5, Catch2 3.16.0, spdlog 1.17.0, nlohmann-json 3.12.0, tl-expected 1.3.1, NSIS 3.11 |
| Target OS | Windows 11 x64 only |
| Last updated | 2026-12-08 |

## Decisions already made

Nothing in this document is left for you to choose. The table records each decision and the reason, so you can write the matching ADR (section 16).

| Decision | Choice | Why |
|----------|--------|-----|
| UI toolkit | Dear ImGui 1.92.9 on SDL3 3.4.18 (SDL renderer backend). Qt is not used | C++ 201 lessons 10 and 11 and the [desktop-cpp capstone](../../desktop-cpp/TDD.md) teach this stack. A second stack would need its own full specification (Qt models, Qt SQL, deployment tool, licence duties) that this TDD does not carry |
| Error strategy | `tl::expected<T, Error>` (alias `Result<T>`) at every module boundary; exceptions only inside a module for programmer errors and `std::bad_alloc`; the UI turns an `Error` into a message | `std::expected` needs C++23; lesson 06 teaches `tl::expected` for C++20 |
| UI pattern | Presenter style: `fl_ui` keeps plain view-state structs and draws them every frame; views never call SQLite | ImGui is immediate mode, so state lives outside the widgets |
| SQLite access | C API behind RAII wrappers in `fl_sqlite` (no ORM, no Qt SQL) | Keeps `fl_core` free of GUI and OS headers (R-01) |
| Thread hand-off | One background job at a time on a `std::jthread`; events go through a mutex-protected `EventQueue` that the UI thread drains once per frame | Simple to reason about and to test |
| Library files | Content-addressed: a stored file is named by the SHA-256 of its bytes | Duplicates are detected by name, an existing file is never overwritten, hostile original names never reach the disk path |
| SHA-256 | Windows CNG (`BCrypt*` API) behind the `Hasher` interface | Never hand-write cryptography; the interface keeps `fl_core` portable |
| Attachments | A link table `attachment(note_id, file_id)` between a note item and a file item | One stored copy; a recording can be attached to many notes |
| Collections | Flat (no nesting), no manual order | Nesting needs cycle checks that add risk and no acceptance value |
| Full-text index | Stand-alone FTS5 table `item_fts` kept in sync by triggers (not external-content) | The indexed `tags` column comes from another table |
| Timestamps | Integer Unix time in milliseconds, UTC, in the database; shown in the local zone as `yyyy-MM-dd HH:mm` | No zone bugs in stored data |
| Paging | The list shows 50 rows per page with Previous and Next | Removes the need for a virtualised list |
| Thumbnails | None; a text label shows the media type | Not needed by any requirement |
| Backup format | Own container `FLBK` version 1 (section 9.8) | No zip dependency; gives you a parser to harden (section 10) |
| Installer | Hand-written NSIS 3.11 script, per user, no CPack | Full control of per-user install, silent switches and the uninstall question |
| Logging | spdlog 1.17.0 rotating file sink | Rotation is solved; you specify what is logged and what is not |
| Settings file | JSON, read with nlohmann-json 3.12.0 | One small well-known library |
| Sanitizer | MSVC AddressSanitizer plus a concurrency stress test. ThreadSanitizer does not exist for MSVC | The course ran MSVC ASan on Windows; the stress test replaces TSan |
| Two executables | `fieldnotes.exe` (window, no console) and `fieldnotes-cli.exe` (console: `--version`, `--check`) | A window-subsystem program cannot print to PowerShell reliably |
| Test framework | Catch2 3.16.0 only | Same as lesson 08 |

## 1. The brief

**Client:** Marlow and Finch Research Collective, three oral-history researchers who work in archives, libraries and villages with no reliable internet. They collect interview recordings, photos of documents and typed notes. Today everything lives in nested folders and a spreadsheet, and they lose track of which recording belongs to which interview.

**Product:** *Fieldnotes Library* 1.0.0, a local-first Windows desktop app. Everything is stored on the laptop in one SQLite database plus a managed folder of imported files. No account, no server, no network code, no telemetry. The researcher can import a folder of files without freezing the window, write notes and attach imported files to them, tag items and group them into collections, search note text and file titles, back up the whole library to one file and restore it, and install the app with a normal per-user Windows installer.

**At the end you can demo** (section 12.3): import 2 000 files with a live progress bar and a Cancel button, search `weaver 1974` on a 20 000-item library and get hits in under 100 ms, edit a note, quit and relaunch with everything intact, back up and restore, run the sanitizer build and static analysis with zero findings, and install the app from one installer file.

## 2. Goals and non-goals

**Learning goals**

- Ownership: an RAII wrapper for every handle (SQLite connection, statement, Win32 handle, hash object, thread); `std::unique_ptr` by default; no `new`, `delete`, `malloc` or `fopen` in your code.
- Layering: `fl_common`, `fl_core` and `fl_sqlite` have no GUI headers and no Windows headers; they are tested without a window.
- SQLite: schema design, forward-only migrations with `PRAGMA user_version`, transactions, FTS5, WAL, `VACUUM INTO`.
- Concurrency: `std::jthread`, `std::stop_token`, an event queue, one SQLite connection per thread.
- Professional build: CMake presets, vcpkg manifest mode, warnings as errors, MSVC AddressSanitizer, MSVC `/analyze`, clang-tidy.
- Shipping: a per-user NSIS installer with a published SHA-256 checksum.

**Non-goals:** cloud sync, more than one user editing a library, mobile, media playback (the OS opens files), rich-text editing, plugins, text extraction from PDFs, thumbnails, cross-platform builds, an auto-updater, code signing (stretch goal 8).

## 3. Users and stories

| Persona | Needs |
|---------|-------|
| Ines, field researcher | Capture without friction (a whole memory card in one import), works offline, never loses data |
| Tomas, archivist | Consistent tags, search across everything, exports for the collective's report |
| Ada, the collective's IT volunteer | Simple install without admin rights, backups she can verify, a log that shows what happened |

| Id | Story | Requirements |
|----|-------|--------------|
| US-1 | As Ines, I want to import a folder so that every file becomes a library item with its date and size recorded. | R-03, R-05 |
| US-2 | As Ines, I want to cancel a long import so that I can stop a mistaken import without closing the app. | R-04 |
| US-3 | As Ines, I want to write a note and attach files to it so that a recording and its transcript stay together. | R-02, R-16 |
| US-4 | As Tomas, I want tags and collections so that I can group items by village, year and topic. | R-06 |
| US-5 | As Tomas, I want full-text search with a result snippet so that I can find a phrase without remembering where it is. | R-07 |
| US-6 | As Ada, I want one-click backup and restore so that a dead laptop does not mean lost research. | R-09 |
| US-7 | As Ada, I want an installer that needs no admin rights so that I can install it on locked-down machines. | R-11 |
| US-8 | As Ines, I want the app to open a damaged or foreign file safely so that a bad import never crashes it. | R-10 |
| US-9 | As Ada, I want a "Check library" report so that I can tell whether a library is healthy before and after a restore. | R-17 |
| US-10 | As Tomas, I want to export a collection as Markdown files so that I can reuse the text in the report. | R-15 |
| US-11 | As Ines, I want to undo my last edits to a note so that a slip of the keyboard costs nothing. | R-14 |
| US-12 | As Ada, I want old libraries upgraded automatically, libraries from a newer version refused, and the same library never opened twice. | R-08, R-18 |
| US-13 | As Ada, I want one command that builds, tests and checks the code so that every change is verified. | R-01, R-12 |
| US-14 | As Ada, I want a small log that shows what the app did without containing the researchers' notes. | R-13 |

## 4. Requirements and acceptance

### 4.1 Functional requirements

Priority is MoSCoW. Every requirement has one acceptance test with the same number (R-07 is tested by AT-07).

| Id | Requirement | Priority |
|----|-------------|----------|
| R-01 | `fl_common`, `fl_core` and `fl_sqlite` contain no include of SDL3, Dear ImGui or `<windows.h>`; `fl_tests.exe` runs without a window | Must |
| R-02 | Notes: create, read, update, delete, with the limits of section 9.14. File items are created by import; their title can be edited and they can be deleted | Must |
| R-03 | Import a folder recursively on a worker thread with live progress (section 9.4) | Must |
| R-04 | Cancel an import within 1 000 ms; committed batches stay, the running batch is rolled back | Must |
| R-05 | Skip files whose SHA-256 is already in the library and count them as `skipped_duplicate` | Should |
| R-06 | Tags and collections, many-to-many (section 8) | Must |
| R-07 | Full-text search over title, note text and tags with snippets and ranking (section 9.5) | Must |
| R-08 | Schema versioning: a version-1 database is upgraded to version 2; a database with a higher version is refused | Must |
| R-09 | Backup to one `.flbk` file and restore (sections 9.8 and 9.9) | Must |
| R-10 | Hostile files, names, paths, queries and backups never crash the app or write outside the library folder | Must |
| R-11 | Per-user Windows installer, no admin rights (section 9.17) | Must |
| R-12 | Gates: warnings as errors, ASan tests, `/analyze` and clang-tidy with zero findings | Must |
| R-13 | Rotating local log, no note text, no file names (section 9.16) | Should |
| R-14 | Undo of the last 20 saved edits per note (section 9.12) | Could |
| R-15 | Export a collection to a folder of Markdown files (section 9.11) | Could |
| R-16 | Attach file items to notes and detach them | Must |
| R-17 | "Check library" report in the app and as `fieldnotes-cli.exe --check` (section 9.10) | Should |
| R-18 | One process per library, command-line flags and exit codes of section 9.1 | Must |

### 4.2 Non-functional requirements

All timings use a Release build on the developer machine (any x64 laptop with an SSD) and the 20 000-item library of section 12.4.

| Id | Target | How it is measured | Pass |
|----|--------|--------------------|------|
| NF-1 | Cold start to first presented frame | Log line `startup ready ms=<n>` (info level). Start the Release app 5 times on `C:\fl-demo\lib20k`, close it each time, take the median | Median below 2 000 ms |
| NF-2 | Memory while browsing | Open `lib20k`, click Next 20 times, search `weaver`, open 10 notes; then `Get-Process -Id <pid> \| ForEach-Object { [math]::Round($_.WorkingSet64 / 1MB) }` | Below 250 (MB) |
| NF-3 | No data loss when the process is killed during import | Kill test of section 12.2: run 3 times, killing after at least 300, 900 and 1 500 files are processed | `fieldnotes-cli.exe --check` prints `Database: ok` and exits 0 each time |
| NF-4 | Warnings as errors | Build the `windows-ci` preset from scratch (`cmake --build --preset windows-ci-debug --clean-first`) | The build output ends with `0 Warning(s)` and `0 Error(s)` |
| NF-5 | Coverage of `src\common`, `src\core`, `src\sqlite` | OpenCppCoverage command of section 12.2; the number is recorded in `docs\verification.md` | Target 70 percent; reported, not gated |
| NF-6 | UI responsiveness during import | F3 overlay (section 9.7) shows "max frame ms"; read it while importing the 2 000-file tree | Below 100 ms |
| NF-7 | List and search latency | `fl_tools bench-search` (section 12.4) | Median below 100 ms for both benchmark queries |

### 4.3 Acceptance tests

Automated tests are Catch2 test cases in `fl_tests` whose name starts with the id (for example `AT-05 duplicates`). Manual tests are run in the demo and recorded in `docs\verification.md`. Fixed data: seed `20261208`.

| Id | Given | When | Then |
|----|-------|------|------|
| AT-01 | A clean clone | You run `scripts\check.ps1` | Its boundary step prints `boundary ok` (no `#include <SDL3`, `#include <imgui` or `#include <windows.h>` in `src\common`, `src\core`, `src\sqlite`), and `fl_tests.exe` exits 0 from a console with no window |
| AT-02 | An empty library and a fake clock at 1 000 000 ms | You create a note titled `Weaver interview` with body `Loom in the barn, 1974.`, close and reopen the database, advance the clock to 1 000 005 ms and change the body to `Loom in the barn, 1975.` | After the reopen `get` returns the same title and body and `created_at == modified_at == 1000000`; after the update `modified_at == 1000005` and `created_at` is unchanged. A 201-byte title, a title of 3 spaces and a 100 001-byte body return `invalid_argument`; a 200-byte title and a 100 000-byte body succeed |
| AT-03 | The tree from `gen-files --count 2000 --duplicates 100` and an empty library | You import it in the Release build | The `import_run` row has status `completed`, `total_found=2000`, `imported=1900`, `skipped_duplicate=100`, `skipped_other=0`; the time between the log lines `import started` and `import finished` is below 60 000 ms; the F3 overlay never shows a max frame time of 100 ms or more |
| AT-04 | The same tree and an empty library | You click Cancel as soon as "Processed" shows 1 000 or more | Within 1 000 ms the run is `cancelled`; `count(*)` of `item` is a multiple of 100 and equals `import_run.imported`; the folder `files\tmp` is empty; the Close button of the dialog is enabled; a unit test shows `JobRunner::state() == Idle` and no joinable thread after cancel |
| AT-05 | A folder of 10 files where `file-07.txt` has the same bytes as `file-03.txt` | You import it twice | Run 1: `imported=9`, `skipped_duplicate=1`. Run 2: `imported=0`, `skipped_duplicate=10` |
| AT-06 | A note with tags `weaver`, `1974` and `audio`; a collection `Village A` that contains it | You remove tag `audio` from the library, then delete collection `Village A` | The note still exists with 2 tags; the `tag` table lost 1 row; no `item_tag` row references the removed tag; no `collection_item` row remains. `ensure("Weaver")` returns the id of `weaver` (case-insensitive). `rename` of a tag to an existing name returns `conflict` |
| AT-07 | `lib20k` (20 000 items) | You run `fl_tools bench-search --library C:\fl-demo\lib20k --runs 20` and the search tests | Both benchmark queries have median below 100 ms. `weaver 1974` returns at least 5 hits. Query `cafe` finds a note titled `Café Menu`. The hostile queries of section 12.5 return a result (possibly 0 hits), never an exception |
| AT-08 | A fixture database built by migration 1 only, with 3 items; a version-2 database that has an `import_run` row with status `running` | The app opens each (latest version 2) | `PRAGMA user_version` is 2, the 3 items are intact and table `import_run` exists. The `running` row becomes `interrupted` with `finished_at` set and the log line `import run <id> marked interrupted` is written. A copy whose `user_version` is set to 3 is refused with `schema_too_new` (CLI exit code 3), its `user_version` is still 3 afterwards and its file bytes are unchanged |
| AT-09 | A library with 100 items, 20 stored files and 3 tags, and its backup | You delete 10 items, then restore the backup. In a second case you flip the byte at offset 1 000 of a copy of the backup and restore that copy | Case 1: 100 items, 20 files, 3 tags; the ids returned by query `weaver` are identical to those before the backup; `library.db.bak` exists. Case 2: `backup_invalid`, the live library is unchanged |
| AT-10 | The hostile list of section 12.5 | You run the pure-function tests and import the `gen-hostile` folder | Every row of the table passes; the import ends with `total_found=7`, `imported=2`, `skipped_other=5` and no file outside the library root changes. In the failure test the run ends `failed` (the only test that reaches that status) |
| AT-11 | `dist\fieldnotes-setup-1.0.0.exe` | You run the installer silently, start the app, uninstall silently and then repeat with the GUI uninstaller choosing "delete my data" | The installed files and the Start menu shortcut exist (section 9.17); `fieldnotes-cli.exe --version` prints `Fieldnotes Library 1.0.0`; silent uninstall keeps `%LOCALAPPDATA%\FieldnotesLibrary`; the GUI uninstall with Yes removes it; `dumpbin /dependents` shows no DLL that is neither in the install folder nor a Windows system DLL |
| AT-12 | A clean clone in a Developer PowerShell | You run `scripts\asan.ps1`, `scripts\analyze.ps1` and `scripts\tidy.ps1` | They print `ASAN OK`, `ANALYZE OK (0 warnings)` and `TIDY OK (0 findings)`. After you add a use-after-free to a test, `scripts\asan.ps1` fails and the output contains `AddressSanitizer: heap-use-after-free`; after you remove it the script passes |
| AT-13 | A test that writes 120 000 info lines of 100 bytes each, and a note titled `SECRET-TITLE-XYZ` | The test runs and the note is saved and imported as a file named `SECRET-FILE-XYZ.txt` | The log folder holds at most 5 files, each at most 1 048 576 bytes; no log file contains `SECRET-TITLE-XYZ` or `SECRET-FILE-XYZ` |
| AT-14 | A note whose body goes `A`, `B`, `C`, `D` through 3 saves | You press Ctrl+Z 3 times; in a second case you make 21 saves and press Ctrl+Z 25 times | Case 1: the body is `A` after the third press, and a fourth press changes nothing. Case 2: exactly 20 presses change the text, the later ones do nothing |
| AT-15 | A collection with notes titled `a/b`, `CON` and `a/b` | You export it | The folder contains exactly `a_b.md`, `_CON.md` and `a_b (2).md` |
| AT-16 | A note N and a file item F | You attach F to N, delete F, attach a new file F2, then delete N; you also try to attach a note to a note | After deleting F the attachment row is gone and N exists; after deleting N, F2 exists; the note-to-note attach returns `invalid_argument` |
| AT-17 | A healthy library with 3 imported files, then one stored file deleted by hand | You run `fieldnotes-cli.exe --check --library <dir>` before and after the deletion | Before: three lines `Database: ok`, `Missing files: 0`, `Unreferenced files: 0` and exit code 0. After: `Missing files: 1` and exit code 1 |
| AT-18 | A library open in the window | You run `fieldnotes-cli.exe --check --library <dir>`, `fieldnotes-cli.exe --version`, `fieldnotes-cli.exe --bogus`, and start a second `fieldnotes.exe` on the same library | The check exits 2 and prints `Another Fieldnotes Library window already uses this library.` to stderr; `--version` prints `Fieldnotes Library 1.0.0` and exits 0; `--bogus` exits 64 and prints the usage text to stderr; the second window shows a message box with the same sentence and exits with code 2 after you click OK |

## 5. Setup

Do this once, top to bottom, on Windows 11 x64. Every command runs in Windows PowerShell 5.1 or PowerShell 7 unless it says "Developer PowerShell". There are no accounts, no API keys and no network services. The network is used only while the tools download (winget, vcpkg).

### 5.1 Tools

| Tool | Version | Why you need it | Install (Windows, PowerShell) | Check and expected output | Download |
|------|---------|-----------------|-------------------------------|---------------------------|----------|
| Visual Studio Build Tools 2022 with workload "Desktop development with C++" and component "C++ AddressSanitizer" | MSVC 19.40 or newer (the course ran 19.52); a newer Visual Studio edition also works | Compiler, linker, `/analyze`, ASan, Developer PowerShell | `winget install --id Microsoft.VisualStudio.2022.BuildTools -e --override "--passive --wait --add Microsoft.VisualStudio.Workload.VCTools --add Microsoft.VisualStudio.Component.VC.ASAN --includeRecommended"` | Open **Developer PowerShell for VS** from the Start menu and run `cl`; the first line contains `Microsoft (R) C/C++ Optimizing Compiler Version 19.` | https://visualstudio.microsoft.com/downloads/ (Build Tools for Visual Studio) |
| CMake | 3.28 or newer (the course ran 4.3.1) | Build system and presets | `winget install --id Kitware.CMake -e` | `cmake --version` prints `cmake version 3.28` or higher | https://cmake.org/download/ |
| Git | 2.28 or newer (`git init -b` needs it) | vcpkg and your repository | `winget install --id Git.Git -e` | `git --version` prints `git version 2.` and more | https://git-scm.com/downloads |
| Ninja | 1.10 or newer | Generator of the `windows-tidy` preset | `winget install --id Ninja-build.Ninja -e` | `ninja --version` prints a version such as `1.12.1` | https://github.com/ninja-build/ninja/releases |
| vcpkg | tool from any clone newer than 2026.10.16 | Builds the libraries of `vcpkg.json` | Section 5.2 | `& "$env:VCPKG_ROOT\vcpkg.exe" version` prints a line starting `vcpkg package management program version` | https://github.com/microsoft/vcpkg |
| LLVM (clang-cl, clang-tidy, clang-format) | 18 or newer | clang-tidy gate (R-12), format check | `winget install --id LLVM.LLVM -e` | `clang-tidy --version` prints a line containing `LLVM version`. If the command is not found, run `[Environment]::SetEnvironmentVariable('Path', $env:Path + ';C:\Program Files\LLVM\bin', 'User')`, close the terminal and open a new one | https://github.com/llvm/llvm-project/releases |
| NSIS | 3.11 | Builds the installer (R-11) | `winget install --id NSIS.NSIS --version 3.11 -e` | `& "${env:ProgramFiles(x86)}\NSIS\makensis.exe" /VERSION` prints `v3.11` | https://nsis.sourceforge.io/Download |
| OpenCppCoverage | the release winget installs | Coverage number of NF-5 | `winget install --id OpenCppCoverage.OpenCppCoverage -e` | `OpenCppCoverage --help` prints usage text containing `OpenCppCoverage`. If the command is not found, close the terminal and open a new one; if it is still not found, use the full path `& "$env:ProgramFiles\OpenCppCoverage\OpenCppCoverage.exe"` in NF-5 | https://github.com/OpenCppCoverage/OpenCppCoverage |
| Editor | VS Code with extensions `ms-vscode.cpptools` and `ms-vscode.cmake-tools`, or Visual Studio | Editing, building from presets | `winget install --id Microsoft.VisualStudioCode -e`, then `code --install-extension ms-vscode.cpptools` and `code --install-extension ms-vscode.cmake-tools` | `code --list-extensions` lists both ids | https://code.visualstudio.com/ |

If winget asks to accept source agreements, accept them. After each install close the terminal and open a new one so that `PATH` is refreshed. In VS Code add the setting `"cmake.useCMakePresets": "always"` (File, Preferences, Settings, search `cmake.useCMakePresets`).

### 5.2 vcpkg

1. In PowerShell run `git clone https://github.com/microsoft/vcpkg.git "$HOME\vcpkg"` (a full clone, not shallow: the baseline commit must exist in your copy). You see `Cloning into`.
2. Run `& "$HOME\vcpkg\bootstrap-vcpkg.bat" -disableMetrics`. It downloads `vcpkg.exe` and the prompt returns. Check with `Test-Path "$HOME\vcpkg\vcpkg.exe"`; it prints `True`.
3. Run `[Environment]::SetEnvironmentVariable('VCPKG_ROOT', "$HOME\vcpkg", 'User')`, close the terminal and open a new one.
4. Run `echo $env:VCPKG_ROOT`. It prints your `...\vcpkg` folder. If it prints nothing, repeat step 3.

### 5.3 Environment variables, ports, accounts

| Name | Value | Needed by |
|------|-------|-----------|
| `VCPKG_ROOT` | `%USERPROFILE%\vcpkg` (set in 5.2) | `CMakePresets.json` (toolchain file) |
| `PATH` | contains CMake, Git, Ninja, LLVM `bin` | scripts |
| `LOCALAPPDATA` | set by Windows | the app finds its data folder through the Windows API, not this variable |

Ports: none. The app opens no socket. The only exclusivity is the file lock `library.lock` (section 9.2). Accounts and keys: none. Docker: not used.

### 5.4 Smoke test of the environment

Run in a normal PowerShell:

```powershell
cmake --version
git --version
ninja --version
clang-tidy --version
& "$env:VCPKG_ROOT\vcpkg.exe" version
& "${env:ProgramFiles(x86)}\NSIS\makensis.exe" /VERSION
```

Expected: a `cmake version 3.28` or higher line; `git version 2.`; a Ninja version; a clang-tidy block containing `LLVM version`; a `vcpkg package management program version` line; `v3.11`. Then open **Developer PowerShell for VS** and run `cl`. Expected: the `Microsoft (R) C/C++ Optimizing Compiler Version 19.` banner. If any line is missing, redo that row of 5.1.

Commands that need the **Developer PowerShell**: `scripts\asan.ps1`, `scripts\analyze.ps1`, `scripts\tidy.ps1`, `dumpbin`. All other commands run in any PowerShell.

### 5.5 Where the first build is slow

The first `cmake --preset windows` builds SDL3, Dear ImGui, SQLite, spdlog, fmt, nlohmann-json, tl-expected and Catch2 from source through vcpkg. Plan for up to 30 minutes and start it on day one of week 1. Later configures reuse the vcpkg binary cache.

### 5.6 Cleanup

Delete the build products: `Remove-Item -Recurse -Force build, vcpkg_installed, stage, dist, coverage` in the repository folder. Delete the demo data: `Remove-Item -Recurse -Force C:\fl-demo`. Delete the data that running the app without `--library` created: `Remove-Item -Recurse -Force "$env:LOCALAPPDATA\FieldnotesLibrary"`. Uninstall the installed app with its uninstaller (Start menu, or Settings, Apps). To remove the toolchain as well: `Remove-Item -Recurse -Force "$HOME\vcpkg", "$env:LOCALAPPDATA\vcpkg"` (the clone and its binary cache), `[Environment]::SetEnvironmentVariable('VCPKG_ROOT', $null, 'User')`, and `winget uninstall --id <id> -e` for each id of table 5.1 that you no longer want. The repository folder `C:\dev\fieldnotes` is your own work; keep or delete it.

## 6. Project scaffold and configuration files

### 6.1 Folder layout

```text
fieldnotes\
  CMakeLists.txt  CMakePresets.json  vcpkg.json  .clang-format  .clang-tidy  .gitignore
  README.md  THIRD_PARTY_NOTICES.md
  src\common\      Error.hpp  Result.hpp  Handle.hpp  Text.hpp/.cpp  Clock.hpp  Hasher.hpp  Shell.hpp  Log.hpp/.cpp  Version.hpp/.cpp
  src\core\        domain types, repository interfaces, services, FileStore, SettingsStore, JobRunner, EventQueue
  src\sqlite\      Database, Statement, Transaction, Migrator, repository implementations
  src\platform\    BcryptHasher, KnownFolders, InstanceLock, ShellOpen, DriveInfo
  src\ui\          view-state structs, screens, SDL/ImGui setup
  src\app\         main.cpp for fieldnotes.exe (composition root)
  src\cli\         main.cpp for fieldnotes-cli.exe
  tools\           main.cpp for fl_tools.exe (gen-library, gen-files, gen-hostile, bench-search)
  tests\           test_*.cpp, CMakeLists.txt
  scripts\         check.ps1  asan.ps1  analyze.ps1  tidy.ps1  package.ps1
  installer\       fieldnotes.nsi
  docs\            USER-GUIDE.md  verification.md  adr\  diagrams\
```

Do not place the repository under a folder named `src`, `tests` or `tools` (for example use `C:\dev\fieldnotes`), because the clang-tidy script filters headers by path.

### 6.2 Create the repository (week 1, task 1.2)

1. `New-Item -ItemType Directory C:\dev\fieldnotes; Set-Location C:\dev\fieldnotes; git init -b main`. Output: `Initialized empty Git repository`.
2. Create the folders: `New-Item -ItemType Directory -Force src\common, src\core, src\sqlite, src\platform, src\ui, src\app, src\cli, tools, tests, scripts, installer, docs\adr, docs\diagrams | Out-Null`.
3. Create the six root files of 6.3 to 6.7 with exactly the content shown there: `vcpkg.json`, `CMakePresets.json`, `CMakeLists.txt`, `.gitignore`, `.clang-format`, `.clang-tidy`.
4. Copy the seven `.drawio` files of this TDD's `diagrams\` folder into `docs\diagrams\` (they are your starting diagrams; update them to the as-built design in week 6): `Copy-Item "<Code101>\capstones\_practice\P09-cpp-desktop-app\diagrams\*.drawio" docs\diagrams\`, where `<Code101>` is the folder that holds your copy of the Code101 repository.
5. First configure (this starts the slow vcpkg build): `cmake --preset windows`. Expected tail: `-- Generating done` and `-- Build files have been written to: C:/dev/fieldnotes/build/windows`. It stops with `CMake Error` about `find_package` only if `vcpkg.json` is wrong; see 6.7.

### 6.3 `vcpkg.json`

```json
{
  "$schema": "https://raw.githubusercontent.com/microsoft/vcpkg-tool/main/docs/vcpkg.schema.json",
  "name": "fieldnotes",
  "version": "1.0.0",
  "builtin-baseline": "9eec002df1cd109f8f104cd966a763daf9751489",
  "dependencies": [
    "sdl3",
    { "name": "imgui", "features": ["sdl3-binding", "sdl3-renderer-binding"] },
    { "name": "sqlite3", "features": ["fts5"] },
    "tl-expected",
    "nlohmann-json",
    "spdlog"
  ],
  "default-features": ["tests"],
  "features": {
    "tests": {
      "description": "Catch2, for the unit tests in tests/",
      "dependencies": ["catch2"]
    }
  }
}
```

| Key | Meaning |
|-----|---------|
| `name`, `version` | Package name (lower case) and version; keep `1.0.0` |
| `builtin-baseline` | The vcpkg commit that fixes every library version; do not change it during the sprint |
| `sqlite3` with feature `fts5` | The vcpkg SQLite build has no FTS5 unless this feature is on; without it `CREATE VIRTUAL TABLE ... USING fts5` fails |
| `imgui` features | The SDL3 platform backend and the SDL renderer backend |
| `default-features`, `features.tests` | Catch2 is installed by default; `--x-feature` is never needed |

Versions this resolves to at the baseline: sdl3 3.4.18, imgui 1.92.9, sqlite3 3.53.4, tl-expected 1.3.1, nlohmann-json 3.12.0, spdlog 1.17.0 (with fmt 12.2.0), catch2 3.16.0. vcpkg prints the exact versions while it installs.

### 6.4 `CMakePresets.json`

```json
{
  "version": 6,
  "cmakeMinimumRequired": { "major": 3, "minor": 28, "patch": 0 },
  "configurePresets": [
    {
      "name": "base",
      "hidden": true,
      "binaryDir": "${sourceDir}/build/${presetName}",
      "toolchainFile": "$env{VCPKG_ROOT}/scripts/buildsystems/vcpkg.cmake",
      "cacheVariables": {
        "VCPKG_TARGET_TRIPLET": "x64-windows-static-md",
        "VCPKG_INSTALLED_DIR": "${sourceDir}/vcpkg_installed"
      }
    },
    {
      "name": "windows",
      "displayName": "Visual Studio generator, Debug and Release, with tests",
      "inherits": "base",
      "condition": { "type": "equals", "lhs": "${hostSystemName}", "rhs": "Windows" }
    },
    {
      "name": "windows-ci",
      "displayName": "Same, warnings are errors",
      "inherits": "windows",
      "cacheVariables": { "FL_WARNINGS_AS_ERRORS": "ON" }
    },
    {
      "name": "windows-asan",
      "displayName": "MSVC AddressSanitizer (Developer PowerShell)",
      "inherits": "windows",
      "cacheVariables": { "FL_SANITIZE": "ON" }
    },
    {
      "name": "windows-analyze",
      "displayName": "MSVC /analyze (Developer PowerShell)",
      "inherits": "windows",
      "cacheVariables": { "FL_ANALYZE": "ON" }
    },
    {
      "name": "windows-tidy",
      "displayName": "Ninja and clang-cl, writes compile_commands.json for clang-tidy (Developer PowerShell)",
      "inherits": "base",
      "generator": "Ninja",
      "cacheVariables": {
        "CMAKE_BUILD_TYPE": "Debug",
        "CMAKE_CXX_COMPILER": "clang-cl",
        "CMAKE_EXPORT_COMPILE_COMMANDS": "ON",
        "FL_BUILD_TESTS": "OFF"
      }
    }
  ],
  "buildPresets": [
    { "name": "windows-debug", "configurePreset": "windows", "configuration": "Debug" },
    { "name": "windows-release", "configurePreset": "windows", "configuration": "Release" },
    { "name": "windows-ci-debug", "configurePreset": "windows-ci", "configuration": "Debug" },
    { "name": "windows-asan-debug", "configurePreset": "windows-asan", "configuration": "Debug" },
    { "name": "windows-analyze-debug", "configurePreset": "windows-analyze", "configuration": "Debug" }
  ],
  "testPresets": [
    { "name": "windows", "configurePreset": "windows", "configuration": "Debug", "output": { "outputOnFailure": true } },
    { "name": "windows-ci", "configurePreset": "windows-ci", "configuration": "Debug", "output": { "outputOnFailure": true } },
    { "name": "windows-asan", "configurePreset": "windows-asan", "configuration": "Debug", "output": { "outputOnFailure": true } }
  ]
}
```

Notes: Debug and Release of one preset write into the same folder `build\<preset>\out\`, so the last build wins. `ctest --preset windows` and NF-5 need the Debug build (`cmake --build --preset windows-debug`); AT-03, AT-04 and every NF measurement need the Release build (`cmake --build --preset windows-release`). Build the one you need right before you use it. `VCPKG_INSTALLED_DIR` shares one library install between all presets. `windows-tidy` has no tests because clang-tidy only needs the sources and the compile database.

### 6.5 `CMakeLists.txt` (root)

```cmake
cmake_minimum_required(VERSION 3.28)
project(fieldnotes VERSION 1.0.0 LANGUAGES CXX)

set(CMAKE_CXX_STANDARD 20)
set(CMAKE_CXX_STANDARD_REQUIRED ON)
set(CMAKE_CXX_EXTENSIONS OFF)
set(CMAKE_RUNTIME_OUTPUT_DIRECTORY "${CMAKE_BINARY_DIR}/$<1:out>")

option(FL_BUILD_TESTS "Build fl_tests (needs the vcpkg feature tests)" ON)
option(FL_WARNINGS_AS_ERRORS "Treat every compiler warning as an error" OFF)
option(FL_SANITIZE "MSVC AddressSanitizer build" OFF)
option(FL_ANALYZE "MSVC /analyze build" OFF)

if((FL_SANITIZE OR FL_ANALYZE) AND NOT CMAKE_CXX_COMPILER_ID STREQUAL "MSVC")
  message(FATAL_ERROR "FL_SANITIZE and FL_ANALYZE need the MSVC compiler (cl.exe)")
endif()
if(FL_SANITIZE)
  set(CMAKE_MSVC_DEBUG_INFORMATION_FORMAT ProgramDatabase)
  string(REGEX REPLACE "/RTC[1csu]+" "" CMAKE_CXX_FLAGS_DEBUG "${CMAKE_CXX_FLAGS_DEBUG}")
  add_compile_options(/fsanitize=address /D_DISABLE_STRING_ANNOTATION /D_DISABLE_VECTOR_ANNOTATION /D_DISABLE_OPTIONAL_ANNOTATION)
  add_link_options(/INCREMENTAL:NO)
endif()
if(FL_ANALYZE)
  add_compile_options(/analyze /analyze:external-)
endif()

find_package(SDL3 CONFIG REQUIRED)
find_package(imgui CONFIG REQUIRED)
find_package(unofficial-sqlite3 CONFIG REQUIRED)
find_package(tl-expected CONFIG REQUIRED)
find_package(nlohmann_json CONFIG REQUIRED)
find_package(spdlog CONFIG REQUIRED)

add_library(fl_warnings INTERFACE)
target_compile_options(fl_warnings INTERFACE
    "$<$<CXX_COMPILER_ID:MSVC>:/W4;/permissive-;/utf-8;/external:anglebrackets;/external:W0>"
    "$<$<NOT:$<CXX_COMPILER_ID:MSVC>>:-Wall;-Wextra;-Wpedantic>"
    "$<$<AND:$<BOOL:${FL_WARNINGS_AS_ERRORS}>,$<CXX_COMPILER_ID:MSVC>>:/WX>"
    "$<$<AND:$<BOOL:${FL_WARNINGS_AS_ERRORS}>,$<NOT:$<CXX_COMPILER_ID:MSVC>>>:-Werror>")

add_library(fl_hardening INTERFACE)
target_compile_options(fl_hardening INTERFACE
    "$<$<AND:$<CXX_COMPILER_ID:MSVC>,$<CONFIG:Release>>:/GS;/guard:cf;/sdl>")
target_link_options(fl_hardening INTERFACE
    "$<$<AND:$<CXX_COMPILER_ID:MSVC>,$<CONFIG:Release>>:/GUARD:CF;/DYNAMICBASE;/NXCOMPAT>")

# A folder is built as soon as it has a CMakeLists.txt, so the sprint can grow week by week.
foreach(dir src/common src/core src/sqlite src/platform src/ui src/app src/cli tools)
  if(EXISTS "${CMAKE_CURRENT_SOURCE_DIR}/${dir}/CMakeLists.txt")
    add_subdirectory(${dir})
  endif()
endforeach()

if(FL_BUILD_TESTS AND EXISTS "${CMAKE_CURRENT_SOURCE_DIR}/tests/CMakeLists.txt")
  enable_testing()
  add_subdirectory(tests)
endif()

if(TARGET fieldnotes AND TARGET fieldnotes_cli)
  install(TARGETS fieldnotes fieldnotes_cli RUNTIME DESTINATION .)
  install(FILES THIRD_PARTY_NOTICES.md docs/USER-GUIDE.md DESTINATION .)
  set(CMAKE_INSTALL_SYSTEM_RUNTIME_DESTINATION .)
  include(InstallRequiredSystemLibraries)
endif()
```

| Part | Why |
|------|-----|
| `CMAKE_RUNTIME_OUTPUT_DIRECTORY` with `$<1:out>` | All executables land in `build\<preset>\out\` with no per-configuration subfolder (same trick as the lessons) |
| `FL_SANITIZE` block | `ProgramDatabase` replaces `/ZI`, which ASan does not support; the `string(REGEX REPLACE ...)` line removes the run-time checks `/RTC1`, which Microsoft lists as incompatible with ASan; the three `_DISABLE_*_ANNOTATION` macros avoid `LNK2038 mismatch detected for 'annotate_string'` because vcpkg built the libraries without ASan; `/INCREMENTAL:NO` avoids a linker warning |
| `/analyze:external-` | Keeps the analyser out of vcpkg headers |
| `fl_warnings` | `/W4` (MSVC) or `-Wall -Wextra -Wpedantic` (clang-cl); `/WX` or `-Werror` only in the `windows-ci` preset (NF-4) |
| `fl_hardening` | MSVC `/GS`, `/guard:cf`, `/sdl` and linker `/GUARD:CF`, `/DYNAMICBASE`, `/NXCOMPAT` in Release |
| `InstallRequiredSystemLibraries` | Copies the Visual C++ runtime DLLs next to the program so that a clean Windows 11 starts it (the static-md triplet links the runtime dynamically) |

### 6.6 Per-folder `CMakeLists.txt`

Every library and executable links `fl_warnings` and `fl_hardening` PRIVATE. Every library has `target_include_directories(<t> PUBLIC ${CMAKE_SOURCE_DIR}/src)` so that includes read `#include "common/Error.hpp"`.

| Target | File | Type and output | Sources | Links | First built |
|--------|------|-----------------|---------|-------|-------------|
| `fl_common` | `src/common` | STATIC library; `target_compile_definitions(fl_common PUBLIC FL_VERSION="${PROJECT_VERSION}")` | `*.cpp` in the folder | PUBLIC `tl::expected`, `spdlog::spdlog` | week 1 |
| `fl_core` | `src/core` | STATIC | `*.cpp` | PUBLIC `fl_common`, `nlohmann_json::nlohmann_json` | week 2 |
| `fl_sqlite` | `src/sqlite` | STATIC | `*.cpp` | PUBLIC `fl_core`; PRIVATE `unofficial::sqlite3::sqlite3` | week 2 |
| `fl_platform` | `src/platform` | STATIC | `*.cpp` | PUBLIC `fl_common`; PRIVATE `bcrypt`, `ole32`, `shell32` | week 3 |
| `fl_ui` | `src/ui` | STATIC | `*.cpp` | PUBLIC `fl_core`; PRIVATE `SDL3::SDL3`, `imgui::imgui` | week 1 |
| `fieldnotes` | `src/app` | `add_executable(fieldnotes WIN32 ...)`; `target_link_options(fieldnotes PRIVATE "/ENTRY:mainCRTStartup")` so that `main` is the entry point of a window-subsystem program (do not include `SDL3/SDL_main.h`; it would define a second entry point) | `main.cpp` | PRIVATE `fl_ui`, `fl_sqlite`, `fl_platform` | week 1 |
| `fieldnotes_cli` | `src/cli` | console executable; `set_target_properties(fieldnotes_cli PROPERTIES OUTPUT_NAME fieldnotes-cli)` | `main.cpp` | PRIVATE `fl_sqlite`, `fl_platform` | week 5 |
| `fl_tools` | `tools` | console executable `fl_tools.exe` | `main.cpp` | PRIVATE `fl_sqlite`, `fl_platform` | week 3 |
| `fl_tests` | `tests` | console executable; `file(GLOB TEST_SOURCES CONFIGURE_DEPENDS test_*.cpp)`, `find_package(Catch2 3 CONFIG REQUIRED)`, `include(Catch)`, `catch_discover_tests(fl_tests)` (as in lesson 08) | `test_*.cpp` | PRIVATE `fl_ui`, `fl_sqlite`, `fl_platform`, `Catch2::Catch2WithMain` | week 1 |

In week 1 `fl_ui` is the only library with GUI code; `fl_tests` links the targets that exist at that time. Add a dependency to the link line in the week it is first built.

### 6.7 Remaining root files

`.gitignore`:

```text
build/
vcpkg_installed/
stage/
dist/
coverage/
CMakeUserPresets.json
compile_commands.json
*.log
*.db
*.db-wal
*.db-shm
*.flbk
.vs/
.idea/
.cache/
```

`.clang-format`:

```yaml
BasedOnStyle: LLVM
IndentWidth: 4
ColumnLimit: 110
AccessModifierOffset: -4
PointerAlignment: Left
AllowShortFunctionsOnASingleLine: Inline
```

`.clang-tidy` (checks that you can explain; `scripts\tidy.ps1` turns every finding into a failure):

```yaml
Checks: >
  -*,
  bugprone-*,
  -bugprone-easily-swappable-parameters,
  clang-analyzer-*,
  performance-*,
  cppcoreguidelines-owning-memory,
  cppcoreguidelines-slicing,
  cppcoreguidelines-special-member-functions,
  misc-const-correctness,
  modernize-use-nullptr,
  modernize-use-override
WarningsAsErrors: ''
FormatStyle: none
```

| Key | Meaning |
|-----|---------|
| `Checks` | `-*` removes all checks first; the listed groups and single checks are added; a leading `-` removes one. `cppcoreguidelines-owning-memory` flags raw `new` and `malloc` (R-12 "no naked new") |
| `WarningsAsErrors: ''` | The file says what to look for; the script enforces it with `--warnings-as-errors=*` |

If `cmake --preset windows` fails: `Could not find toolchain file: /scripts/buildsystems/vcpkg.cmake` means `VCPKG_ROOT` is not set in this terminal (redo 5.2 step 3 and open a new terminal); `Could not find a package configuration file provided by "SDL3"` means `vcpkg.json` is not in the repository root or has a typo (compare with 6.3).

### 6.8 Scripts (you write them; this is their contract)

Each script runs from the repository root, stops at the first failing step (`$ErrorActionPreference = 'Stop'` and a check of `$LASTEXITCODE` after every native command), prints the last line shown below on success, and exits 1 otherwise.

| Script | Shell | Steps in order | Success line |
|--------|-------|----------------|--------------|
| `scripts\check.ps1` | any | 1. `cmake --preset windows-ci`. 2. `cmake --build --preset windows-ci-debug`. 3. `ctest --preset windows-ci`. 4. Boundary: search `src\common`, `src\core`, `src\sqlite` recursively for the patterns `#include <SDL3`, `#include <imgui` and `#include <windows.h>`; any match fails and prints the file and line; success prints `boundary ok`. 5. Format: `clang-format --dry-run --Werror` on every `.cpp` and `.hpp` under `src`, `tests`, `tools` | `CHECK OK` |
| `scripts\asan.ps1` | Developer PowerShell | `cmake --preset windows-asan`, `cmake --build --preset windows-asan-debug`, `ctest --preset windows-asan` | `ASAN OK` |
| `scripts\analyze.ps1` | Developer PowerShell | `cmake --preset windows-analyze`, `cmake --build --preset windows-analyze-debug --clean-first` with the output saved in `build\analyze.log`; count the lines that contain `warning C` and do not contain `vcpkg_installed`; a count above 0 fails and prints those lines | `ANALYZE OK (0 warnings)` |
| `scripts\tidy.ps1` | Developer PowerShell | 1. `cmake --preset windows-tidy`. 2. Build a header filter `^<repository path with each backslash doubled>[/\\](src|tests|tools)[/\\]`. 3. Run `clang-tidy -p build\windows-tidy --warnings-as-errors=* --header-filter=<filter>` on every `.cpp` under `src` and `tools`; any non-zero exit fails | `TIDY OK (0 findings)` |
| `scripts\package.ps1` | Developer PowerShell | 1. `cmake --preset windows`, `cmake --build --preset windows-release`. 2. Read the version from `build\windows\out\fieldnotes-cli.exe --version` (third word). 3. `Remove-Item -Recurse -Force stage, dist -ErrorAction SilentlyContinue`, `New-Item -ItemType Directory dist | Out-Null`, then `cmake --install build\windows --config Release --prefix stage`. 4. `makensis.exe /NOCD /DVERSION=<version> installer\fieldnotes.nsi` (full path under `${env:ProgramFiles(x86)}\NSIS`; without `/NOCD`, makensis changes into `installer\` and the relative paths `stage\` and `dist\` of the script would point to the wrong folder), output `dist\fieldnotes-setup-<version>.exe`. 5. Write `dist\fieldnotes-setup-<version>.exe.sha256` containing the lower-case SHA-256 (from `Get-FileHash`), two spaces and the file name, ending with a newline | `PACKAGE OK dist\fieldnotes-setup-<version>.exe` |

## 7. Architecture

**Diagram 1: System context.** Open [diagrams/01-context.drawio](diagrams/01-context.drawio) (VS Code extension "Draw.io Integration", id `hediet.vscode-drawio`, or drag the file onto https://app.diagrams.net).

How to read it:
- Blue box: the system you build (`fieldnotes.exe`). Dashed boxes: people and things outside it.
- Ines and Tomas use the window; Ada backs up, restores and runs the installer.
- The app reads source folders on import, asks the Windows shell to open files in their default program, and reads and writes `.flbk` backup files. No arrow leaves the laptop.

**Diagram 2: Runtime parts.** Open [diagrams/02-containers.drawio](diagrams/02-containers.drawio) (same viewer).

How to read it:
- The big grey box is the single process `fieldnotes.exe`; it opens no network port. Blue: the UI thread. Yellow: logic. Green: storage and OS adapters. Dashed: outside the process.
- The UI thread calls `fl_core` services and starts the `JobRunner` worker thread, which also runs `fl_core` services and logs.
- `fl_sqlite` implements the repository interfaces of `fl_core` and talks to `library.db`; `fl_core` copies and renames stored files in the `files` folder; `fl_platform` supplies hashing and Windows calls; the UI loads and saves `settings.json`.

**Diagram 4: Developer and runtime topology.** Open [diagrams/04-deployment.drawio](diagrams/04-deployment.drawio).

How to read it:
- Everything runs on one laptop. Blue: tools. Yellow: build inputs and outputs. Green: what a user runs and its data. The only outside connection is HTTPS (443) while vcpkg downloads sources.

**Diagram 5: Module dependencies.** Open [diagrams/05-module-dependencies.drawio](diagrams/05-module-dependencies.drawio).

How to read it:
- An arrow means "links against". Red modules (`fl_core`, `fl_common`) have no GUI and no Windows headers; green `fl_sqlite` has none either (the boundary check of `scripts\check.ps1` covers `src\common`, `src\core` and `src\sqlite`), and `fl_platform` (green) is the only library besides `fl_ui` and the executables that includes Windows headers. An arrow against this direction is a design error.

```mermaid
sequenceDiagram
    participant U as UI thread
    participant J as Import job (jthread)
    participant S as Own SQLite connection
    U->>J: start(folder, stop_token)
    J-->>U: Scanning event, then Progress(total)
    loop each batch of 100 files
        J->>J: hash, copy to files/tmp
        J->>S: BEGIN, INSERT items, rename files into place, COMMIT
        J-->>U: Progress event (queued, at most every 100 ms)
    end
    U->>J: request_stop()
    J->>S: ROLLBACK running batch, delete its tmp files
    J-->>U: Finished(cancelled)
```

### 7.1 Modules (one CMake target each, dependency direction one way)

| Target | Contents | May depend on |
|--------|----------|---------------|
| `fl_common` | `Error`, `ErrorCode`, `Result<T>`, `Handle` (RAII for a handle with a deleter), text helpers (`trim`, `utf8_valid`, `utf8_truncate`, `sanitise_filename`, `format_size`, `hex`), the ports `Clock`, `Hasher`, `Shell`, `PathProbe`, logging setup, `version()` | nothing in the project |
| `fl_core` | Domain structs, repository interfaces, `FileStore`, services (`LibraryService`, `ImportService`, `SearchService`, `BackupService`, `CheckService`, `ExportService`), `SettingsStore`, `JobRunner`, `EventQueue`, `path_guard` | `fl_common` |
| `fl_sqlite` | `Database`, `Statement`, `Transaction`, `Migrator`, `SqliteStore` (the implementation of the repository interfaces) | `fl_core` |
| `fl_platform` | `BcryptHasher`, `known_folder_local_app_data()`, `InstanceLock`, `ShellOpen`, `WinPathProbe` (calls `is_reparse_point()` and `drive_is_fixed()`) | `fl_common` |
| `fl_ui` | View-state structs, screens, SDL and ImGui setup, font loading, dialogs | `fl_core` |
| `fieldnotes` (`src\app`) | `main`, composition root: builds the objects and injects the ports | `fl_ui`, `fl_sqlite`, `fl_platform` |
| `fieldnotes_cli` (`src\cli`) | `--version`, `--check` | `fl_sqlite`, `fl_platform` |
| `fl_tools` | `gen-library`, `gen-files`, `gen-hostile`, `bench-search` | `fl_sqlite`, `fl_platform` |
| `fl_tests` | Unit and integration tests; integration tests use a temporary folder `%TEMP%\fl-tests-<8 hex digits>` removed by the fixture | `fl_ui`, `fl_sqlite`, `fl_platform` |

Ports (interfaces in `fl_common`, implemented elsewhere so tests can fake them): `Clock` (`now_ms()` returns UTC Unix milliseconds; `SystemClock` is the real one), `Hasher` (streaming SHA-256: `update(span<const std::byte>)`, `finish()` returns 32 bytes; `BcryptHasher` is the real one), `Shell` (`open(path)`; `ShellOpen` is the real one), `PathProbe` (`is_reparse_point(path)` is true for a symbolic link or junction, `drive_is_fixed(path)` is true when `GetDriveTypeW` returns `DRIVE_FIXED` and the path does not start with `\\`; `WinPathProbe` is the real one; `ImportService` and `SettingsStore` receive it, so `fl_core` needs no Windows header).

### 7.2 Threads and rules

| Rule | Value |
|------|-------|
| Threads | The UI thread (SDL events, ImGui, the UI database connection) and at most one `JobRunner` worker (`std::jthread`) |
| Connections | One SQLite connection per thread, opened with `SQLITE_OPEN_READWRITE \| SQLITE_OPEN_CREATE \| SQLITE_OPEN_FULLMUTEX`; a connection is never used by two threads at the same time |
| Worker to UI | Only through `EventQueue<JobEvent>`; the UI drains it completely once per frame. The worker never calls SDL or ImGui |
| UI to worker | `request_stop()` on the `std::stop_token` source; the worker checks it before every file and after every 1 MiB chunk (1 048 576 bytes) |
| Progress events | At most one per 100 ms (`steady_clock`) and always one after each batch commit and at the end |
| One job | `JobRunner::start` returns `busy_job` while another job runs |
| `JobRunner` states | `Idle`, `Running`, `Stopping`; `Idle` to `Running` on start, `Running` to `Stopping` on `request_stop`, `Running` or `Stopping` to `Idle` when the job function returns and the thread is joined. No other transition |
| Window close during a job | The UI calls `request_stop()`, shows "Stopping...", waits for `Idle` (at most 1 000 ms by the cancel rule), then exits |
| Detached threads | Forbidden |
| Main loop | Runs once per display refresh (vsync), always |

### 7.3 Error model

`Error` has `code` (an `ErrorCode`), `message` (the user text of section 9.15, never containing note text or file names) and `detail` (technical text for the log, also free of note text and file names). Exceptions never cross a module boundary. `ErrorCode` values: `invalid_argument`, `not_found`, `conflict`, `schema_too_new`, `db_busy`, `db_corrupt`, `disk_full`, `io_error`, `path_rejected`, `file_missing`, `backup_invalid`, `lock_held`, `busy_job`, `open_denied`, `cancelled`.

SQLite result mapping: `SQLITE_BUSY` or `SQLITE_LOCKED` after the 5 000 ms busy timeout to `db_busy`; `SQLITE_FULL` to `disk_full`; `SQLITE_CORRUPT` or `SQLITE_NOTADB` to `db_corrupt`; `SQLITE_CONSTRAINT_UNIQUE` on tag or collection name to `conflict`; any other failure to `io_error` with the SQLite message in `detail`. There is no automatic retry: the user retries.

## 8. Data model

**Diagram 3: Entity-relationship diagram.** Open [diagrams/03-data-model.drawio](diagrams/03-data-model.drawio).

How to read it:
- Each box is a table; `PK` primary key, `FK` foreign key. Yellow `item` is the main table, blue tables exist from schema version 1, green `import_run` and the column `item.import_run_id` arrive with version 2, grey `item_fts` is the search index.
- A line with a crow's foot means one row on the single side relates to zero or more rows on the foot side; the label names the foreign key column and its delete rule ("cascade" deletes the child rows, "set null" clears the column).
- `attachment` appears with two lines to `item`: `note_id` (the note) and `file_id` (the file).

### 8.1 Conventions

SQLite types: `INTEGER`, `TEXT`. Text is UTF-8. Time columns are Unix milliseconds UTC. Booleans are not used. Tag and collection names are compared with `COLLATE NOCASE`, which folds ASCII letters only: `Weaver` equals `weaver`, but `Café` and `café` are two different tags. Length limits are in UTF-8 bytes and are checked in the service and by `CHECK` constraints using `length(CAST(<column> AS BLOB))`.

### 8.2 Tables (schema version 2)

**`item`**

| Column | Type | Null | Default | Rule |
|--------|------|------|---------|------|
| `id` | INTEGER | no | rowid | `PRIMARY KEY` |
| `kind` | TEXT | no | | `CHECK (kind IN ('note','file'))` |
| `title` | TEXT | no | | 1 to 200 bytes after trimming |
| `body` | TEXT | no | `''` | 0 to 100 000 bytes; always `''` for files |
| `created_at` | INTEGER | no | | Unix ms |
| `modified_at` | INTEGER | no | | Unix ms, at least `created_at` |
| `content_hash` | TEXT | yes | NULL | 64 lower-case hex digits; set for files only; unique |
| `rel_path` | TEXT | yes | NULL | `files/<first 2 hex digits>/<hash><ext>`, files only |
| `original_name` | TEXT | yes | NULL | file name as found, control characters replaced by a space, at most 255 bytes; files only |
| `size_bytes` | INTEGER | yes | NULL | at least 1 and at most 2 147 483 648; files only |
| `media_type` | TEXT | yes | NULL | from the table in 9.13; files only |
| `import_run_id` | INTEGER | yes | NULL | version 2; `REFERENCES import_run(id) ON DELETE SET NULL` |

Table constraint: either `kind='note'` and `content_hash`, `rel_path`, `original_name`, `size_bytes`, `media_type` are all NULL, or `kind='file'` and all five are NOT NULL.

**`tag`**: `id INTEGER PRIMARY KEY`; `name TEXT NOT NULL COLLATE NOCASE UNIQUE` with `CHECK (length(CAST(name AS BLOB)) BETWEEN 1 AND 40 AND name = trim(name))`; `created_at INTEGER NOT NULL`.

**`item_tag`**: `item_id INTEGER NOT NULL REFERENCES item(id) ON DELETE CASCADE`; `tag_id INTEGER NOT NULL REFERENCES tag(id) ON DELETE CASCADE`; `PRIMARY KEY (item_id, tag_id)`. At most 20 tags per item (checked in the service).

**`collection`**: `id INTEGER PRIMARY KEY`; `name TEXT NOT NULL COLLATE NOCASE UNIQUE` with `CHECK (length(CAST(name AS BLOB)) BETWEEN 1 AND 60 AND name = trim(name))`; `created_at INTEGER NOT NULL`.

**`collection_item`**: `collection_id INTEGER NOT NULL REFERENCES collection(id) ON DELETE CASCADE`; `item_id INTEGER NOT NULL REFERENCES item(id) ON DELETE CASCADE`; `added_at INTEGER NOT NULL`; `PRIMARY KEY (collection_id, item_id)`.

**`attachment`**: `note_id INTEGER NOT NULL REFERENCES item(id) ON DELETE CASCADE`; `file_id INTEGER NOT NULL REFERENCES item(id) ON DELETE CASCADE`; `created_at INTEGER NOT NULL`; `PRIMARY KEY (note_id, file_id)`. A trigger `trg_attachment_kinds` (BEFORE INSERT) raises `RAISE(ABORT, 'attachment_kind')` unless the row of `note_id` has `kind='note'` and the row of `file_id` has `kind='file'`; the service maps that message to `invalid_argument`.

**`import_run`** (version 2)

| Column | Type | Null | Default | Rule |
|--------|------|------|---------|------|
| `id` | INTEGER | no | rowid | `PRIMARY KEY` |
| `folder` | TEXT | no | | folder chosen by the user |
| `started_at` | INTEGER | no | | Unix ms |
| `finished_at` | INTEGER | yes | NULL | Unix ms; NULL while running |
| `status` | TEXT | no | `'running'` | `CHECK (status IN ('running','completed','cancelled','failed','interrupted'))` |
| `total_found` | INTEGER | no | 0 | directory entries examined (files and reparse-point entries; plain folders are not counted) |
| `imported` | INTEGER | no | 0 | items committed |
| `skipped_duplicate` | INTEGER | no | 0 | |
| `skipped_other` | INTEGER | no | 0 | `empty`, `too_large`, `unreadable`, `ignored_name`, `link` |
| `error_text` | TEXT | yes | NULL | the error `message` when `failed` |

**`item_fts`** (FTS5, stand-alone):

```sql
CREATE VIRTUAL TABLE item_fts USING fts5(
    title, body, tags,
    tokenize = 'unicode61 remove_diacritics 2',
    prefix = '2 3'
);
```

`rowid` equals `item.id`. `remove_diacritics 2` makes `cafe` match `Café`. The triggers (all in migration 1):

| Trigger | Fires | Action |
|---------|-------|--------|
| `trg_item_ai` | AFTER INSERT ON `item` | insert `(rowid, title, body, tags)` = `(new.id, new.title, new.body, '')` |
| `trg_item_au` | AFTER UPDATE OF `title`, `body` ON `item` | update the row with that rowid: `title`, `body` |
| `trg_item_ad` | AFTER DELETE ON `item` | delete the row with that rowid |
| `trg_item_tag_ai`, `trg_item_tag_ad` | AFTER INSERT or DELETE ON `item_tag` | set `tags` of the row `item_id` to the names of all its tags joined by one space, in name order (empty string when none) |
| `trg_tag_au` | AFTER UPDATE OF `name` ON `tag` | recompute `tags` for every item that has this tag |

Cascaded deletes fire these triggers, so deleting a tag updates the index.

### 8.3 Indexes

| Index | Columns | Query it serves |
|-------|---------|-----------------|
| `uq_item_hash` (unique, partial `WHERE content_hash IS NOT NULL`) | `item(content_hash)` | Duplicate check during import (R-05) |
| `ix_item_modified` | `item(modified_at DESC, id DESC)` | Default list order |
| `ix_item_kind_modified` | `item(kind, modified_at DESC, id DESC)` | List filtered to notes or files |
| `ix_item_title` | `item(title COLLATE NOCASE, id)` | List sorted by title |
| `ix_item_tag_tag` | `item_tag(tag_id, item_id)` | Items that have a tag; tag counts |
| `ix_collection_item_item` | `collection_item(item_id, collection_id)` | Collections of one item |
| `ix_attachment_file` | `attachment(file_id)` | Notes that use a file; cascade on file delete |

`import_run` has no index on `item.import_run_id` because `import_run` rows are never deleted.

### 8.4 Pragmas

| Pragma | Value | Scope | Reason |
|--------|-------|-------|--------|
| `foreign_keys` | `ON` | every connection (off by default in SQLite) | cascades and checks |
| `journal_mode` | `WAL` | stored in the file; on every open run `PRAGMA journal_mode=WAL` and require the returned row `wal` (a restored or newly created file is not yet in WAL mode) | readers do not block the writer; SQLite documents that WAL needs all processes on one host and does not work on a network filesystem, which is why `library_root` must be on a fixed local drive (section 9.3) |
| `synchronous` | `NORMAL` | every connection | with WAL a power loss can lose the last commits but cannot corrupt the file |
| `busy_timeout` | `5000` (ms) | every connection | |
| `cache_size` | `-8192` (8 MiB) | every connection | bounds memory (NF-2) |

### 8.5 Migrations

Numbered, forward-only, each in one transaction that ends with `PRAGMA user_version = <n>`. The app's `kLatestSchema` is 2. `Migrator::migrate_to(n)` (used by tests with 1) and `migrate_to_latest()` run the missing ones in order; a database whose `user_version` is greater than 2 is never touched and yields `schema_too_new`.

| Migration | Content |
|-----------|---------|
| 0001 | Tables `item` (without `import_run_id`), `tag`, `item_tag`, `collection`, `collection_item`, `attachment`, `item_fts`, all triggers and the indexes of 8.3 (none of them involves `import_run`) |
| 0002 | Table `import_run`; `ALTER TABLE item ADD COLUMN import_run_id INTEGER REFERENCES import_run(id) ON DELETE SET NULL`; startup rule: rows of `import_run` with status `running` found when the app opens a library are set to `interrupted` with `finished_at` = now |

Seed data: none. A new library starts with zero rows and `user_version = 2`.

## 9. Behaviour specification

### 9.1 Command line and exit codes

| Program | Usage | Behaviour |
|---------|-------|-----------|
| `fieldnotes.exe` | `fieldnotes.exe [--library <folder>] [--log-level debug\|info\|warn\|error]` | Opens the window. `--library` overrides `library_root` for this run only, is not saved, is checked like `library_root` (9.3) and its folder is created when missing. An unknown flag, a flag without its value or a log level outside the four shows a message box `Unknown option: <flag>` and exits 64 |
| `fieldnotes-cli.exe` | `fieldnotes-cli.exe --version` | Prints `Fieldnotes Library 1.0.0` and a newline to stdout; exit 0 |
| `fieldnotes-cli.exe` | `fieldnotes-cli.exe --check [--library <folder>]` | Section 9.10; never migrates; without `--library` it uses the `library_root` of `settings.json` |
| `fieldnotes-cli.exe` | any other arguments | Prints `Usage: fieldnotes-cli --version \| --check [--library <folder>]` to stderr; exit 64 |
| `fl_tools.exe` | `gen-library`, `gen-files`, `gen-hostile`, `bench-search` | Section 12.4; a wrong or missing flag prints the usage line of that command to stderr and exits 64 |

Exit codes of both programs: 0 success; 1 failure (fatal startup error, or a check that found a problem); 2 library already in use; 3 library schema newer than the app; 64 bad command line. The window program writes the reason to the log and shows it in a message box (`SDL_ShowSimpleMessageBox`) before exiting with 1, 2 or 3.

### 9.2 Files and folders

| Path (Windows) | Content | Created by |
|----------------|---------|------------|
| `%LOCALAPPDATA%\Programs\FieldnotesLibrary\` | The installed program (section 9.17) | the installer |
| `%LOCALAPPDATA%\FieldnotesLibrary\` | App data root `<app>` | first start |
| `<app>\settings.json` | Section 9.3 | first start |
| `<app>\logs\fieldnotes.log`, `fieldnotes.1.log` to `fieldnotes.4.log` | Log files (section 9.16) | first start |
| `<app>\library\` | Default library root `<root>` | first start |
| `<root>\library.db`, `library.db-wal`, `library.db-shm` | The SQLite database and its WAL files | opening the library |
| `<root>\library.db.bak` | Previous database kept by a restore | restore |
| `<root>\library.lock` | Lock file, opened with sharing mode 0 (no sharing) for the whole run. A second opener fails with a sharing violation, which is mapped to `lock_held`. The file may stay on disk | opening the library |
| `<root>\files\<hh>\<hash><ext>` | Stored files. `<hash>` is 64 lower-case hex digits, `<hh>` its first 2 digits, `<ext>` is `.` plus the lower-case extension of the original name when it matches `[a-z0-9]{1,8}`, otherwise empty | import |
| `<root>\files\tmp\` | Files being copied (`<random 16 hex digits>.part`); emptied at every start | import |
| `<root>\restore-tmp\` | Staging folder of a restore; deleted at the end of every restore and at every start | restore |
| `<root>\backup-tmp\` | Holds `snapshot.db`, the `VACUUM INTO` copy made by a backup; deleted at the end of every backup and at every start | backup |

The path of `<app>` comes from `SHGetKnownFolderPath(FOLDERID_LocalAppData)` (in `fl_platform`) plus `FieldnotesLibrary`. Open order at start: resolve `<root>`, create folders, acquire `library.lock`, open the database, read `user_version` and refuse a value above 2 before anything is written (`schema_too_new`), set the pragmas of 8.4, migrate, mark `running` imports `interrupted`, empty `files\tmp`, `restore-tmp` and `backup-tmp`.

### 9.3 `settings.json`

```json
{
  "version": 1,
  "library_root": "",
  "log_level": "info"
}
```

| Key | Type | Default | Rule |
|-----|------|---------|------|
| `version` | integer | 1 | Must be 1; another value is treated as damaged |
| `library_root` | string | `""` | Empty means `<app>\library`. Otherwise an absolute path on a fixed local drive (`GetDriveTypeW` returns `DRIVE_FIXED`); a path that starts with `\\` (UNC, network) is rejected without asking Windows, and removable or network drives are rejected with `path_rejected` |
| `log_level` | string | `info` | `debug`, `info`, `warn` or `error`; the command-line flag overrides it for one run |

A missing file is created with these defaults. A file that is not valid JSON, has a wrong type or `version` other than 1 is renamed to `settings.json.bad` (an existing `.bad` is overwritten), defaults are used and a `warn` line is logged. The file is written to `settings.json.tmp` and renamed over `settings.json`.

### 9.4 Import (R-03, R-04, R-05, R-10)

Start: the user picks a folder; `ImportService.start(folder)` creates an `import_run` row (`running`) and starts the job.

1. **Scan.** Enumerate recursively with `std::filesystem::recursive_directory_iterator` (options `skip_permission_denied`). For each entry: if `is_reparse_point()` is true (file or folder), it counts as `total_found` +1 and `skipped_other` +1 (reason `link`), it is not read and the iterator does not descend into it (`disable_recursion_pending()`); otherwise a plain folder is not counted and is entered; otherwise a regular file is added to the list. Names `Thumbs.db`, `desktop.ini`, `.DS_Store` (case-insensitive) and names starting with `~$` count as found and as `skipped_other` (reason `ignored_name`) and are not added to the list. The list is sorted by the UTF-8 bytes of the generic path, ascending. After the scan write `total_found` (links, ignored names and listed files) and the `skipped_other` count of the links and ignored names to the `import_run` row. The UI shows "Scanning... N files" while scanning.
2. **Process files in order, in batches of 100 files.** A batch is the next 100 list entries, whatever their outcome. For each file:
   1. If the stop token is set: cancel (step 4).
   2. Open the file for reading. On failure (including sharing violation or access denied): `skipped_other` (`unreadable`).
   3. Size 0: `skipped_other` (`empty`). Size above 2 147 483 648 bytes: `skipped_other` (`too_large`).
   4. Stream the bytes in chunks of 1 048 576 bytes into the hasher and, at the same time, into `files\tmp\<random>.part`. Check the stop token after each chunk; if set, delete the `.part` file and cancel. A read or write error: delete the `.part`, `skipped_other` (`unreadable`), or fail the run with `disk_full` when the error is "no space".
   5. Look up the hash in `item.content_hash` and in the hashes already remembered for this batch (the batch's rows are not inserted until step 3, so the lookup must cover both). Found in either: delete the `.part`; `skipped_duplicate` +1. Not found: remember the file and its hash for the commit step.
3. **Commit the batch.** `BEGIN`; for each remembered file insert one `item` row (`kind='file'`, `title` = the file name without its last extension, cut to 200 bytes at a code-point boundary, and `Untitled` when empty; `body` `''`; `created_at` = `modified_at` = now; `content_hash`; `rel_path`; `original_name`; `size_bytes`; `media_type`; `import_run_id`) and move its `.part` to `files\<hh>\<hash><ext>` (create `files\<hh>` first); if that target already exists (leftover of an earlier killed run) keep the existing file and delete the `.part`; add this batch's counts of `imported`, `skipped_duplicate` and `skipped_other` to the `import_run` row; `COMMIT`. If any step of the batch fails: `ROLLBACK`, delete the batch's `.part` files and renamed files that this batch created, and fail the run. After the commit send a Progress event.
4. **Cancel.** `ROLLBACK` the running batch (if open), delete its `.part` files and the files this batch created in `files\<hh>`, set status `cancelled`, `finished_at`. Committed batches stay.
5. **Finish.** Status `completed` and `finished_at` when the list is exhausted; status `failed` with `error_text` on a fatal error. The Finished event carries the counters.

Progress shown: `Processed` = files handled so far (all outcomes, starting at the number of links and ignored names found by the scan) out of `total_found`; counters `Imported`, `Duplicates`, `Skipped`. A skipped file is never fatal. File extension to `media_type` table: 9.13.

Worked example (AT-03, AT-04): 2 000 files, the last 100 are copies of the first 100. Batches 1 to 19 (1 900 files) have no duplicates, so each commit adds 100 items. If Cancel is clicked while batch 11 is running (files 1 001 to 1 100), batches 1 to 10 are committed: 1 000 items, `imported=1000`, and the files of batch 11 are rolled back. A second full import of the same tree then reports `imported=900` and `skipped_duplicate=1100` (1 000 already stored plus the 100 copies), and the library holds 1 900 items.

State machine of `import_run.status`: **Diagram 6.** Open [diagrams/06-import-run-states.drawio](diagrams/06-import-run-states.drawio).

How to read it:
- The black dot is the start. Yellow `running` is the only active state. Green states are normal ends, red states are abnormal ends.
- `running` leads to `completed` when all files are done, `cancelled` after a stop request, `failed` on a fatal error, and `interrupted` when the process was killed (found at the next start). Terminal states never change.
- Forbidden: any transition out of a terminal state; any transition into `running` except at creation.

### 9.5 Search and list (R-07)

Page size 50. Offset paging: `LIMIT 50 OFFSET <page*50>`. Every list or search call returns `{rows, total}`; `total` is a `count(*)` with the same filters.

Filters (combine with AND): kind (`all`, `note`, `file`), tag id, collection id. Sort: `modified` (default: `modified_at DESC, id DESC`) or `title` (`title COLLATE NOCASE, id`).

Query text to FTS5 expression (`build_match`):

1. Reject text longer than 200 bytes: `invalid_argument` ("Search text is too long (maximum 200 bytes).").
2. Split on ASCII space, tab, CR, LF; drop empty pieces.
3. Drop pieces that contain no ASCII letter, no ASCII digit and no byte at or above 0x80.
4. Keep the first 10 pieces.
5. In each piece double every `"` and wrap it in `"`.
6. Append `*` after the closing quote of the last piece (prefix search).
7. Join with one space. No pieces left: no FTS, the call is a plain filtered list.

Examples: `weaver 1974` gives `"weaver" "1974"*`; `say "hi"` gives `"say" """hi"""*`; `  -  ` gives no FTS; `NEAR(` gives `"NEAR("*`.

Search statement (parameters are bound, never concatenated): rows come from `item_fts` joined to `item` on `rowid = id`, `WHERE item_fts MATCH :match` plus the filters, `ORDER BY bm25(item_fts, 10.0, 1.0, 5.0), item.modified_at DESC, item.id DESC` (the weights are for title, body, tags; a smaller bm25 value is a better match). Each row has `id`, `kind`, `title`, `snippet` = `snippet(item_fts, 1, '[', ']', '...', 12)` (the text of column `body` with at most 12 tokens around the match, matches in square brackets, three dots as ellipsis), `tags` (names joined by `, ` in name order) and `modified_at`. A row whose body is empty shows no snippet.

List rows (no query) have the same fields with an empty snippet.

### 9.6 Note editing (R-02, R-14)

Item editor states: `Clean` (editor text equals the saved item), `Dirty` (text differs; the 1 500 ms timer runs from the last keystroke), `Invalid` (the title is empty after trimming).

| From | Event | To | Action |
|------|-------|----|--------|
| `Clean` | any edit | `Dirty` or `Invalid` | restart timer |
| `Dirty` | 1 500 ms without a keystroke, focus leaves the editor, another item is selected, Ctrl+S, window closes | `Clean` | save through `LibraryService.update`: trims the title, sets `modified_at` = now, status text "Saved HH:mm:ss". If the save returns an error the state stays `Dirty`, the message toast of 9.7 shows the error text, and the timer restarts only at the next keystroke (a window close then discards the unsaved text after the toast) |
| `Dirty` | title becomes empty | `Invalid` | no save; red text `Title is required (1 to 200 bytes).` |
| `Invalid` | title becomes non-empty | `Dirty` | restart timer |
| `Invalid` | another item is selected or the window closes | `Clean` | discard the invalid edit and reload the last saved title and body |

The title buffer has capacity 201 bytes and the body buffer 100 001 bytes (limit plus the terminating zero), so the widget itself cannot exceed the limits; the service still validates. Allocate the buffers on the heap (`std::vector<char>`), never as large local arrays (MSVC `/analyze` reports C6262 for large stack buffers).

### 9.7 Screens

Window: 1 280 x 800 points at 100 percent display scale (multiplied by the display scale, as lesson 10 does), minimum 800 x 500. Font: `%WINDIR%\Fonts\segoeui.ttf` at 18 points loaded with `AddFontFromFileTTF`; if the file is missing the ImGui default font is used. Keyboard navigation is on.

| Area | Content and behaviour |
|------|-----------------------|
| Menu bar | **File**: Import folder... (Ctrl+I), Back up library..., Restore library..., Check library, Export collection... (week 6, task 6.6; omit the item if you dropped R-15), Settings, Quit (Alt+F4). **Edit**: New note (Ctrl+N), Undo (Ctrl+Z; week 6, task 6.5, R-14; omit the item if you dropped R-14), Delete item (Del). **View**: Metrics overlay (F3). **Help**: About |
| Left panel (260 points) | Kind radio buttons All, Notes, Files. List "Tags" (name and item count, click to filter, click again to clear; right-click: Rename..., Delete...). List "Collections" (same, plus button New collection) |
| Centre | Search box with hint `Search notes and files` (Ctrl+F focuses it; the search runs 300 ms after the last keystroke); Sort combo (Modified, Title); table with columns Title, Kind, Tags, Modified; for a search the snippet is shown under the title; pager `Previous`, `Page n of m`, `Next`; line `N items` or `N results`. Selecting a row opens it in the right panel |
| Right panel (420 points) | **Note**: title field, body field (multiline), tag chips each with an `x` button and an "Add tag" field (Enter adds; creates the tag when new), collection chips with `x` and an "Add to collection" combo, attachments list (title, Open, Detach) and button "Attach file..." (modal list of file items with its own search box, 20 per page, button Attach), Delete button, status text. **File**: read-only original name, size (`format_size`), media type, hash (first 12 hex digits), imported time, the notes it is attached to, editable title, tag and collection chips, Open button (enabled for allowed media types only, section 9.13), Delete button |
| Import dialog (modal) | Button "Choose folder..." (`SDL_ShowOpenFolderDialog`; its callback may run on another thread, so it only pushes the chosen path into the `EventQueue`), the path, Start, progress bar (`Processed` of `total_found`), counters Imported, Duplicates, Skipped, Cancel (enabled while running), Close (enabled when not running) |
| Delete confirmation (modal) | `Delete "<title>"? Tag and collection links and attachments of this item are removed. A stored file is deleted too. This cannot be undone.` Buttons Delete and Cancel |
| Settings window | Library folder (path text), button "Change library folder..." (picks a folder; it must exist, be on a fixed drive, and be empty or contain `library.db`, else `path_rejected` with the library-folder text of 9.15; on success saves `settings.json` and shows `Restart Fieldnotes Library to open the new library.`), button "Open log folder" (`ShellOpen` of `<app>\logs`), log level combo |
| About | `Fieldnotes Library`, version, SQLite version (`sqlite3_libversion()`), Dear ImGui version (`IMGUI_VERSION`), SDL version, the licence list of `THIRD_PARTY_NOTICES.md` |
| Message toast | Errors appear as a red line at the bottom of the window for 5 000 ms with the exact message of 9.15 |
| F3 overlay | Top-right box: last frame ms, max frame ms of the last 5 000 ms, working set in MB (`GetProcessMemoryInfo`), database file size in MB, last list or search query ms |

Window close or Quit: save a dirty note, stop a running job (7.2), close the connections, release the lock, exit 0.

### 9.8 Backup file format `FLBK` version 1 (R-09)

All integers are little endian. A file is Header, Entries, Trailer.

| Part | Offset or order | Size | Content |
|------|-----------------|------|---------|
| Header | 0 | 16 bytes | bytes 0 to 3: ASCII `FLBK`; bytes 4 to 7: `format_version` = 1 (u32); bytes 8 to 11: `schema_version` of the stored database (u32); bytes 12 to 15: `entry_count` (u32, 1 to 1 000 000) |
| Entry | repeated `entry_count` times | `1 + 2 + path_len + 8 + 32 + size` | `kind` (u8: 1 database, 2 stored file); `path_len` (u16, 1 to 240); `path` (UTF-8, `/` separators); `size` (u64); `sha256` (32 bytes of the data); then `size` bytes of data |
| Trailer | last | 32 bytes | SHA-256 of every byte before the trailer |

Rules: the first entry is the only `kind=1`, its `path` is `library.db`, and it is a snapshot made with `VACUUM INTO '<root>\backup-tmp\snapshot.db'` (so it is consistent while the UI writes; the snapshot is deleted when the backup ends). The `kind=2` entries follow, one for every `item` row of kind `file` of the snapshot whose stored file exists, in ascending `rel_path` order; a file item whose stored file is missing is skipped, a `warn` line is logged and the result message gets the suffix `, <n> files missing`. Every `kind=2` path must match `^files/[0-9a-f]{2}/[0-9a-f]{64}(\.[a-z0-9]{1,8})?$` and its first two digits must equal the first two hash digits of the name. Paths are unique. Data are written in 1 048 576-byte chunks; hashes are computed while writing. After the snapshot exists and before the file is written, check free space on the target drive: snapshot size plus the sizes of the stored files to copy plus 104 857 600 (100 MiB); otherwise `disk_full`. A cancelled or failed backup deletes the partial file. Backup name suggested by the dialog: `fieldnotes-yyyyMMdd-HHmm.flbk` (local time) with filter `*.flbk`.

Worked example: a snapshot of exactly 8 192 bytes and no stored files gives 16 (header) + (1 + 2 + 10 + 8 + 32 = 53) (entry head for the 10-byte path `library.db`) + 8 192 + 32 (trailer) = 8 293 bytes; the database data start at offset 69. A stored file entry for `files/ab/<64 hex>.wav` has `path_len` 77 (9 + 64 + 4) and a head of 1 + 2 + 77 + 8 + 32 = 120 bytes.

Result of a backup: message `Backup written: <items> items, <files> files, <size>` where `<size>` is `format_size` of the file.

### 9.9 Restore (R-09, R-10)

**Diagram 7: Restore flow.** Open [diagrams/07-restore-flow.drawio](diagrams/07-restore-flow.drawio).

How to read it:
- Blue: user actions. Yellow: checks and decisions. Green: changes to the library. Red: the safe stop that leaves the live library untouched.
- Read top to bottom; both "No" and an invalid backup lead to the same red stop.

Steps (the worker does 3 to 5, the UI thread does 6 and 7 because they need the UI connection closed):

1. Pick a `.flbk` file (`SDL_ShowOpenFileDialog`, filter `*.flbk`, one file).
2. Confirmation modal: `Restore replaces the current library. The current database is kept as library.db.bak. Continue?` (Restore, Cancel).
3. Verify the container in one streaming pass: magic, `format_version` 1, `entry_count` limits, every path rule, unique paths, sums of sizes within the file size, each entry hash, the trailer hash. Any failure: `backup_invalid`.
4. Check free space: sum of the entries plus 100 MiB, else `disk_full`.
5. Stage: copy every `kind=2` entry whose target file does not exist into `files\<hh>\`; check the target with `path_guard` (9.13) first; write the `kind=1` data to `restore-tmp\library.db`; open it read-only; run `PRAGMA integrity_check` (must return the single row `ok`) and read `user_version` (must be 1 or 2 and equal the header `schema_version`; above 2 gives `schema_too_new`, any other mismatch `backup_invalid`). Failure: delete `restore-tmp`, stop; files already copied into `files\` stay as unreferenced files and the items and database of the live library are unchanged.
6. Close the UI connection and any other connection. Delete leftover `library.db-wal` and `library.db-shm`. Rename `library.db` to `library.db.bak` (replace an existing `.bak`). Move `restore-tmp\library.db` to `library.db`.
7. Reopen the library (this migrates a version-1 backup to 2), refresh the lists, delete `restore-tmp`, show `Restore finished: <items> items`.

Files of the live library that are not in the backup stay on disk (they belong to `library.db.bak`).

### 9.10 Check library (R-17)

Output is exactly three lines, in this order:

```text
Database: ok
Missing files: 0
Unreferenced files: 0
```

`Database:` is `ok` when `PRAGMA integrity_check` returns the single row `ok`, otherwise the first returned line. `Missing files` = rows of `item` with `kind='file'` whose `rel_path` does not exist under `<root>`. `Unreferenced files` = files below `<root>\files` (excluding `files\tmp`) that no `item.rel_path` names. Exit code 0 when `Database: ok` and `Missing files: 0` (unreferenced files do not fail the check: a killed import can leave some); exit 1 otherwise. In the window the three lines appear in a modal. The CLI takes the lock, opens `library.db` with `SQLITE_OPEN_READWRITE` and without `SQLITE_OPEN_CREATE` (so SQLite can recover the WAL that a killed process left), runs only reads and never migrates; a newer schema gives exit 3 and a lock held by another process exit 2. If `<root>\library.db` does not exist the CLI writes the `path_rejected` library-folder text of 9.15 to stderr and exits 1.

### 9.11 Export a collection (R-15)

File, Export collection...: choose a collection in a small modal, then a folder (`SDL_ShowOpenFolderDialog`). Create `<chosen>\<sanitise_filename(collection name)>-yyyyMMdd\` (local date; an existing folder gets ` (2)`, ` (3)` appended). For every **note** of the collection write `<sanitise_filename(title)>.md`; duplicate names (compared case-insensitively) get ` (2)`, ` (3)` before `.md`. File content, UTF-8 without BOM, `\n` line ends:

```text
# <title>

Tags: <tag names joined by ", ", or the word none>
Attachments: <titles of attached files joined by ", ", or the word none>

<body>
```

File items are not copied. Result message `Exported <n> notes`. The destination of every write is checked with `path_guard`.

### 9.12 Undo (R-14)

Per note, in memory only: every successful save pushes the previous `{title, body}` onto a stack of at most 20 entries (the oldest is dropped). Ctrl+Z with the note selected and no text field being edited pops the top entry, writes it back through `LibraryService.update` (which is a normal save) and does not push. Selecting another note keeps each note's stack until the app exits.

### 9.13 Rules and calculations

**`format_size(bytes)`**: below 1 024: `<n> B`. Below 1 048 576: bytes / 1 024 with one decimal and `KiB`. Below 1 073 741 824: bytes / 1 048 576, `MiB`. Otherwise bytes / 1 073 741 824, `GiB`. One decimal, rounding half away from zero. Examples: 1 023 gives `1023 B`; 1 536 gives `1.5 KiB`; 1 048 576 gives `1.0 MiB`; 2 147 483 648 gives `2.0 GiB`; 1 113 088 000 gives `1.0 GiB`.

**Local time text**: `yyyy-MM-dd HH:mm` from `std::chrono::zoned_time` with `std::chrono::current_zone()`. Example: 1 767 225 600 000 ms is `2026-01-01 00:00` in UTC.

**Media type by extension** (lower-case extension of the original name; no content sniffing):

| Extensions | `media_type` | "Open" enabled |
|------------|--------------|----------------|
| `txt` | `text/plain` | yes |
| `md` | `text/markdown` | yes |
| `pdf` | `application/pdf` | yes |
| `jpg`, `jpeg` | `image/jpeg` | yes |
| `png` | `image/png` | yes |
| `gif` | `image/gif` | yes |
| `wav` | `audio/wav` | yes |
| `mp3` | `audio/mpeg` | yes |
| `m4a` | `audio/mp4` | yes |
| `flac` | `audio/flac` | yes |
| `ogg` | `audio/ogg` | yes |
| anything else | `application/octet-stream` | no: `open_denied` |

"Open" calls `ShellOpen` (`ShellExecuteW` with verb `open`, after `CoInitializeEx(nullptr, COINIT_APARTMENTTHREADED | COINIT_DISABLE_OLE1DDE)` on the UI thread) with the stored path, only after `path_guard` confirms the path is inside `<root>\files`; if the stored file does not exist the result is `file_missing`.

**`sanitise_filename(name)`**, steps in order: 1. replace each of `< > : " / \ | *` and the question mark character and every code point below U+0020 with `_`; 2. remove leading spaces and trailing spaces and dots; 3. cut to 100 bytes at a code-point boundary, then remove trailing spaces and dots again; 4. an empty result becomes `untitled`; 5. if the text before the first `.` equals (case-insensitive) one of `CON`, `PRN`, `AUX`, `NUL`, `COM1` to `COM9`, `LPT1` to `LPT9`, prefix `_`.

| Input | Output |
|-------|--------|
| `a/b` | `a_b` |
| `CON` | `_CON` |
| `nul.txt` | `_nul.txt` |
| `report.` | `report` |
| `name ` (trailing space) | `name` |
| `a:b*c.txt` | `a_b_c.txt` |
| `..\..\evil.txt` | `.._.._evil.txt` |
| `..` | `untitled` |
| empty string | `untitled` |
| `café – 1974` | `café – 1974` |

**`path_guard.is_within(root, candidate)`**: both paths go through `std::filesystem::weakly_canonical`; the result is true only when `root` is a path-component prefix of `candidate` (compare components, case-insensitively on Windows), not a text prefix.

| root | candidate | Result |
|------|-----------|--------|
| `D:\lib` | `D:\lib\files\ab\x` | true |
| `D:\lib` | `D:\lib\files\..\..\x` | false |
| `D:\lib` | `D:\lib2\x` | false (text prefix, different folder) |
| `D:\lib` | `E:\lib\x` | false |
| `D:\lib` | `D:\LIB\files\x` | true |

**Original name for display and storage** (`item.original_name`): the file name with every code point below U+0020 and U+007F replaced by one space, cut to 255 bytes at a code-point boundary.

**File item title**: the file name without its last extension (`archive.tar.gz` gives `archive.tar`), cut to 200 bytes at a code-point boundary, trimmed; `Untitled` when empty.

### 9.14 Validation limits

| Field | Limit | Message (exact) |
|-------|-------|-----------------|
| Title | 1 to 200 bytes after trimming ASCII whitespace; valid UTF-8 | `Title is required (1 to 200 bytes).` |
| Note body | 0 to 100 000 bytes; valid UTF-8 | `Note text is too long (maximum 100000 bytes).` |
| Tag name | 1 to 40 bytes, no leading or trailing space | `Tag names are 1 to 40 bytes and cannot start or end with a space.` |
| Tags per item | at most 20 | `An item can have at most 20 tags.` |
| Collection name | 1 to 60 bytes, no leading or trailing space | `Collection names are 1 to 60 bytes.` |
| Search text | at most 200 bytes | `Search text is too long (maximum 200 bytes).` |
| Imported file | 1 byte to 2 147 483 648 bytes | counted, no message |

Trimming means removing ASCII space, tab, CR and LF at both ends.

### 9.15 Error messages

| Code | Shown text (exact) |
|------|--------------------|
| `invalid_argument` | the validation message of 9.14, or `That action is not allowed for this item.` for attachment kind errors |
| `not_found` | `That item no longer exists.` |
| `conflict` | `A tag or collection with that name already exists.` |
| `schema_too_new` | `This library was created by a newer version of Fieldnotes Library (schema <n>). Install the newer version.` |
| `db_busy` | `The library is busy. Try again in a moment.` |
| `db_corrupt` | `The library database is damaged. Restore a backup.` |
| `disk_full` | `There is not enough free disk space.` |
| `io_error` | `A file could not be read or written.` |
| `path_rejected` | `Choose an empty folder or a Fieldnotes library on a local drive.` for library folders; `That file name is not allowed.` everywhere else |
| `file_missing` | `The stored file is missing from the library folder.` |
| `backup_invalid` | `This is not a valid Fieldnotes backup, or it is damaged.` |
| `lock_held` | `Another Fieldnotes Library window already uses this library.` |
| `busy_job` | `Another task is still running.` |
| `open_denied` | `This file type is not opened from the app.` |
| `cancelled` | no text; the Finished event carries the status |

### 9.16 Logging (R-13)

spdlog rotating file sink: file `<app>\logs\fieldnotes.log`, maximum size 1 048 576 bytes, 4 rotated files (the current file plus `fieldnotes.1.log` to `fieldnotes.4.log` is at most 5 files). Pattern: `[%Y-%m-%d %H:%M:%S.%e] [%l] [%n] %v` in local time. Logger names: `app`, `db`, `import`, `backup`.

| What | Level | Content |
|------|-------|---------|
| Start and stop | info | `start version=1.0.0`, `stop`, `startup ready ms=<n>` |
| Migration | info | `migrated from=<a> to=<b>` |
| Import | info | `import started run=<id>`, `import cancel requested run=<id>`, `import finished run=<id> status=<s> found=<n> imported=<n> duplicates=<n> skipped=<n> ms=<n>`, `import run <id> marked interrupted` |
| Backup and restore | info | `backup finished entries=<n> bytes=<n> ms=<n>`, `restore finished items=<n>` |
| Queries | debug | `query=list_page ms=<n> rows=<n>`, `query=search ms=<n> rows=<n>` |
| Problems | warn, error | the `ErrorCode` name and `detail` |

Never logged: note titles or bodies, tag or collection names, original file names, search text. Paths are logged only with the part up to the user profile replaced by `%USERPROFILE%` (function `redact_path`). Hashes are logged only as their first 8 hex digits.

### 9.17 Installer (R-11)

Hand-written NSIS 3.11 script `installer\fieldnotes.nsi`, Modern UI 2 (`!include "MUI2.nsh"`), built by `scripts\package.ps1` with the define `VERSION`.

| Item | Value |
|------|-------|
| Directives | `Unicode True`, `RequestExecutionLevel user`, `SetCompressor /SOLID lzma`, `Name "Fieldnotes Library"`, `OutFile "dist\fieldnotes-setup-${VERSION}.exe"`, `InstallDir "$LOCALAPPDATA\Programs\FieldnotesLibrary"` |
| Pages | Install: `MUI_PAGE_DIRECTORY`, `MUI_PAGE_INSTFILES`, `MUI_PAGE_FINISH` with `!define MUI_FINISHPAGE_RUN "$INSTDIR\fieldnotes.exe"` (the option "Run Fieldnotes Library"). Uninstall: `MUI_UNPAGE_CONFIRM`, `MUI_UNPAGE_INSTFILES`. Language: `!insertmacro MUI_LANGUAGE "English"`. The script is compiled with `/NOCD` from the repository root (6.8), so `stage\` and `dist\` are relative to the repository root |
| Install section | `SetOutPath $INSTDIR`; copy the whole `stage` folder recursively (`File /r "stage\*.*"`: `fieldnotes.exe`, `fieldnotes-cli.exe`, the Visual C++ runtime DLLs, `THIRD_PARTY_NOTICES.md`, `USER-GUIDE.md`); `WriteUninstaller "$INSTDIR\Uninstall.exe"`; shortcut `$SMPROGRAMS\Fieldnotes Library.lnk` to `$INSTDIR\fieldnotes.exe`; registry key `HKCU\Software\Microsoft\Windows\CurrentVersion\Uninstall\FieldnotesLibrary` with `DisplayName` = `Fieldnotes Library`, `DisplayVersion` = `${VERSION}`, `Publisher` = `Marlow and Finch Research Collective`, `DisplayIcon` and `InstallLocation` = the install folder, `UninstallString` = `"$INSTDIR\Uninstall.exe"`, `NoModify` = 1, `NoRepair` = 1 |
| Uninstall section | Delete the installed files, `Uninstall.exe`, the shortcut and the registry key, `RMDir $INSTDIR`. Then `MessageBox MB_YESNO|MB_DEFBUTTON2 "Also delete your library data in $LOCALAPPDATA\FieldnotesLibrary? Libraries stored in another folder are never deleted." /SD IDNO IDNO skip`; on Yes `RMDir /r "$LOCALAPPDATA\FieldnotesLibrary"` |
| Silent use | Install: `/S`. Uninstall: `/S` (the question is answered No by `/SD IDNO`) |

Checks after an install: `Test-Path "$env:LOCALAPPDATA\Programs\FieldnotesLibrary\fieldnotes.exe"` is True; the same folder has `vcruntime140.dll` and `msvcp140.dll`; `Test-Path "$env:APPDATA\Microsoft\Windows\Start Menu\Programs\Fieldnotes Library.lnk"` is True. In a Developer PowerShell, `dumpbin /dependents "$env:LOCALAPPDATA\Programs\FieldnotesLibrary\fieldnotes.exe"` lists only DLLs that are in the install folder or Windows system DLLs. The silent uninstaller returns at once and finishes in the background: wait with `while (Test-Path "$env:LOCALAPPDATA\Programs\FieldnotesLibrary") { Start-Sleep 1 }` (give up after 30 seconds).

### 9.18 Service operations

Every operation returns `Result<T>`. "Tx" means one database transaction.

| Interface | Operation | Input | Output | Errors and rules |
|-----------|-----------|-------|--------|------------------|
| `ItemRepository` | `add_note` | title, body, now | item id | `invalid_argument` (9.14); sets `created_at = modified_at = now` |
| | `get` | id | `Item` | `not_found` |
| | `update` | id, title, body, now | `Item` | `invalid_argument`, `not_found`; only for notes and for the title of files; sets `modified_at = now` |
| | `remove` | id | stored path or none | `not_found`; Tx deletes the row (links cascade); the caller deletes the stored file after commit; a failed file delete is logged as warn |
| | `list` | filter, sort, page | rows and total | 9.5 |
| | `count` | none | number | all items |
| `LibraryService` | `create_note`, `update`, `delete_item`, `set_tags`, `add_to_collection`, `attach`, `detach` | as the repository operation of the same purpose | as the repository operation | The only entry point the UI uses for edits. Each call is one Tx over the repositories; `delete_item` calls `ItemRepository.remove` and, after the commit, deletes the stored file through `FileStore` (a failed delete is logged as `warn`); `update` is the save of 9.6 and the undo of 9.12 |
| `TagRepository` | `ensure` | name | tag id | `invalid_argument`; returns the existing id when the name exists (NOCASE) |
| | `rename` | id, new name | none | `conflict` when another tag has that name; `not_found` |
| | `remove` | id | none | removes the tag and its links only |
| | `attach`, `detach` | item id, tag id | none | `invalid_argument` over 20 tags; attach is idempotent |
| | `list_with_counts` | none | tags with item counts | sorted by name |
| `CollectionRepository` | `create`, `rename`, `remove`, `add_item`, `remove_item`, `list_with_counts` | analogous | analogous | `conflict` on a duplicate name; `add_item` idempotent |
| `AttachmentRepository` | `attach`, `detach` | note id, file id | none | `invalid_argument` unless note and file kinds are right; idempotent |
| | `files_of`, `notes_of` | id | items | |
| `SearchService` | `query` | text, filter, sort, page | rows and total | 9.5; logs query ms at debug |
| `ImportService` | `start` | folder | job handle | `path_rejected` when the folder does not exist; `busy_job`; events `Scanning{found}`, `Progress{processed,total,imported,duplicates,skipped}`, `Finished{status,counters}` |
| `BackupService` | `create`, `restore` | target or source path | job handle | 9.8, 9.9 |
| `CheckService` | `run` | none | three counters | 9.10 |
| `ExportService` | `export_collection` | collection id, folder | count | 9.11 |
| `Migrator` | `current_version`, `migrate_to(n)`, `migrate_to_latest`, `refuse_newer` | | | 8.5 |
| `SettingsStore` | `load`, `save` | | `Settings` | 9.3 |

## 10. Security

The protected assets are the researchers' data (confidentiality, integrity, availability on a laptop) and the integrity of the installed program. There are no accounts and no network.

**Roles and operations**

| Actor | Use the app | Read or write `library.db` and `files` | Install or uninstall | Run `fieldnotes-cli.exe` |
|-------|-------------|----------------------------------------|----------------------|--------------------------|
| The Windows user who installed the app | yes | yes, through the app | yes (per user, no admin) | yes |
| Another Windows user of the same laptop | no | no (the folders are under the first user's profile and inherit its permissions; the app does not change any permission) | their own install only | their own library only |

**Threats and mitigations**

| Id | Threat | Mitigation | Test |
|----|--------|------------|------|
| T1 | Hostile file name (`..`, `CON`, trailing dots, `:`) reaches a path | Stored files are named by hash; original names are only text in the database; export names pass `sanitise_filename`; every write destination passes `path_guard` | AT-10, AT-15 |
| T2 | SQL injection through titles, tags, names | Prepared statements with bound parameters only | AT-10: title `'); DROP TABLE item;--` is stored verbatim and `item` still exists |
| T3 | FTS5 query syntax used as an attack or crash | `build_match` quotes every token and limits length and token count | AT-10 hostile queries |
| T4 | Tampered or truncated backup, entry names such as `files/../../evil` | Streaming verification of magic, limits, path regex, hashes and trailer before anything changes; the database is staged and checked; the old database is kept as `.bak` | AT-09, AT-10 |
| T5 | Junction or symlink that loops or leaves the folder | Reparse points are never followed or read | AT-10 (`loop` junction) |
| T6 | Huge, empty or locked files | 2 GiB cap, empty skipped, locked file counted as `unreadable`; streaming in 1 MiB chunks keeps memory flat | AT-10 |
| T7 | A stored file is opened and runs code | "Open" is allowed only for the media types of 9.13; never for `.exe`, `.bat`, `.cmd`, `.ps1`, `.lnk`, `.js`, `.vbs` or any unknown type | AT-10 (`open_denied` for `x.exe`) |
| T8 | Notes leak into logs | Log content rules of 9.16 | AT-13 |
| T9 | Corruption by a power loss or a killed process | WAL, `synchronous=NORMAL`, batched transactions, `PRAGMA integrity_check` in the kill test | NF-3 |
| T10 | Two processes on one library | `library.lock` (sharing mode 0) | AT-18 |
| T11 | Library on a network drive (WAL is unsafe there) | `library_root` must be on a fixed local drive | unit test with a UNC path expects `path_rejected` |
| T12 | Modified installer | SHA-256 file next to the installer and the `Get-FileHash` command in the user guide; signing is stretch goal 8; no auto-updater | AT-11 |
| T13 | Memory-safety bugs | RAII, no raw `new`, MSVC `/GS`, `/guard:cf`, `/sdl` in Release, ASan and `/analyze` and clang-tidy gates (R-12); treat any sanitizer report as a release blocker | AT-12 |
| T14 | Vulnerable or unknown dependencies | One vcpkg baseline; every dependency and licence listed in `THIRD_PARTY_NOTICES.md` | deliverables checklist |

Input limits: title 200 bytes, body 100 000 bytes, tag 40, collection 60, query 200, file 2 GiB, 20 tags per item, 1 000 000 backup entries, `path_len` 240. Parsers (the backup reader, `build_match`, `settings.json` loading) work on `std::span` or `std::string_view` and check every length before indexing. Secrets: none exist (no keys, no passwords, no network).

## 11. Sprint plan

Six weeks of 12 hours. Each week ends with a demo against runnable exit checks. If you fall behind, drop R-14 and R-15 (week 6) first and use their hours for fixes.

| Week | Phase | Tasks (hours) | Hours | Requirements done | Exit criteria (runnable) |
|------|-------|---------------|-------|-------------------|--------------------------|
| 1 | Walking skeleton | 1.1 Install tools and run the smoke test of 5.4 (2.0). 1.2 Create repository, files of section 6, first `cmake --preset windows` (2.0). 1.3 `fl_common`: `version()`, `Error`, `Result`; one Catch2 test `AT-01 version` expecting `"1.0.0"` (2.0). 1.4 `fieldnotes.exe`: SDL3 window with Dear ImGui showing `Fieldnotes Library 1.0.0`, flag `--library` parsed and ignored, exit codes 0 and 64 (3.5). 1.5 `scripts\check.ps1` with the boundary and format steps (1.5). 1.6 README stub, ADR-001, `docs\verification.md` skeleton (1.0) | 12.0 | R-01 (boundary and test), R-12 (start), R-18 (start) | `scripts\check.ps1` ends with `CHECK OK`; `ctest --preset windows` prints `100% tests passed` with 1 test or more; `build\windows\out\fieldnotes.exe` opens a window showing `Fieldnotes Library 1.0.0` |
| 2 | Data layer | 2.1 Text helpers (`trim`, `utf8_valid`, `utf8_truncate`, `hex`, `format_size`) and `path_guard` with the tables of 9.13 (1.0). 2.2 Logger setup of 9.16 (0.5). 2.3 `Database`, `Statement`, `Transaction` RAII wrappers and error mapping (3.0). 2.4 `Migrator`, migration 0001, pragmas, v1 fixture (2.5). 2.5 Item, tag, collection, attachment repositories with validation and `LibraryService` (3.0). 2.6 FTS triggers and sync tests (1.5). 2.7 `Clock` port and temp-folder test fixture (0.5) | 12.0 | R-02, R-06, R-08 (version 1), R-16 (data part) | `ctest --preset windows` passes with at least 25 test cases (`ctest -N` last line `Total Tests: 25` or more) including AT-02, AT-06 and the v1 part of AT-08; reopening a database in a test returns the same rows |
| 3 | Library UI | 3.1 `BcryptHasher` with the NIST vectors of 12.4 and `known_folder_local_app_data()` (1.0). 3.2 `fl_tools gen-library` (1.5). 3.3 UI shell: layout, menu, Segoe UI font, DPI scale (2.0). 3.4 List, paging, filters, sort (2.5). 3.5 Note editor with autosave and validation text (2.0). 3.6 Tag, collection and attachment UI, delete modal, error toast, `ShellOpen` (2.5). 3.7 `SettingsStore` load, save and defaults, `WinPathProbe` with `drive_is_fixed()` (0.5) | 12.0 | R-02, R-06, R-16 | `fl_tools gen-library --out C:\fl-demo\lib20k --items 20000 --seed 20261208` prints `gen-library: items=20000 notes=14000 files=6000 tags=30 collections=10`; `fieldnotes.exe --library C:\fl-demo\lib20k` shows `20000 items`; paging 20 times shows no visible pause; editing a note title to `Edited by hand`, waiting 2 s and restarting shows the new title |
| 4 | Import and search | 4.1 Migration 0002, `import_run` repository, interrupted rule (1.0). 4.2 `EventQueue`, `JobRunner` (1.5). 4.3 `FileStore` (1.5). 4.4 `ImportService` and `is_reparse_point()` (3.5). 4.5 Import dialog and F3 overlay (1.5). 4.6 `SearchService`, `build_match`, search box (2.0). 4.7 `fl_tools gen-files` and `bench-search` (1.0). | 12.0 | R-03, R-04, R-05, R-07, R-08 (complete), R-10 (size, empty, locked) | AT-03, AT-04, AT-05, AT-07 (benchmark part) and AT-08 pass; `fl_tools bench-search --library C:\fl-demo\lib20k --runs 20` exits 0 |
| 5 | Safety and quality | 5.1 `FLBK` writer and verifier (3.5). 5.2 Restore flow and backup UI (1.5). 5.3 Log rotation and privacy tests (1.0). 5.4 `sanitise_filename`, `gen-hostile`, hostile-input tests including the failure test of AT-10 (2.0). 5.5 `asan.ps1`, `analyze.ps1`, `tidy.ps1`; fix every finding (2.0). 5.6 `CheckService`, the Check library modal, `fieldnotes-cli.exe`, `InstanceLock`, exit codes (2.0) | 12.0 | R-09, R-10, R-12, R-13, R-17, R-18 | AT-09, AT-10, AT-12, AT-13, AT-17 and AT-18 pass; the three scripts print their success lines; the injected use-after-free is caught and then removed |
| 6 | Ship | 6.1 `installer\fieldnotes.nsi`, `scripts\package.ps1`, runtime DLLs (3.0; `cmake --install` needs `docs\USER-GUIDE.md` and `THIRD_PARTY_NOTICES.md`, so write a first version of both in this task and finish them in 6.2 and 6.3). 6.2 About window, Settings window, version stamping, notices (1.5). 6.3 `docs\USER-GUIDE.md` (one page) and final README (1.0). 6.4 Run every AT and NF, fill `docs\verification.md` (3.0). 6.5 Undo (1.0). 6.6 Export (1.5). 6.7 Demo rehearsal, as-built notes, update diagrams (1.0) | 12.0 | R-11, R-14, R-15, all Must items | `scripts\package.ps1` prints `PACKAGE OK`; AT-11, AT-14 and AT-15 pass; the demo script of 12.3 runs from start to end |

Total: 12.0 x 6 = 72.0 hours. Dependencies run in week order: week 3's generator needs week 2's repositories; week 4's import needs week 3's hasher; week 5's backup needs week 3's hasher and week 4's schema; week 6's installer needs the two executables of weeks 1 and 5.

### 11.1 Traceability matrix

| Req | Story | Operation or screen | Data entities | Acceptance test | Sprint week |
|-----|-------|---------------------|---------------|-----------------|-------------|
| R-01 | US-13 | `scripts\check.ps1` boundary step | none | AT-01 | 1 |
| R-02 | US-3 | `ItemRepository`; note editor | `item` | AT-02 | 2, 3 |
| R-03 | US-1 | `ImportService`; import dialog | `item`, `import_run` | AT-03 | 4 |
| R-04 | US-2 | `ImportService` cancel; Cancel button | `import_run`, `item` | AT-04 | 4 |
| R-05 | US-1 | `ImportService` duplicate check | `item.content_hash` | AT-05 | 4 |
| R-06 | US-4 | `TagRepository`, `CollectionRepository`; left panel, chips | `tag`, `item_tag`, `collection`, `collection_item` | AT-06 | 2, 3 |
| R-07 | US-5 | `SearchService`; search box | `item_fts`, `item`, `item_tag` | AT-07 | 4 |
| R-08 | US-12 | `Migrator`; startup | `user_version`, `import_run` | AT-08 | 2, 4 |
| R-09 | US-6 | `BackupService`; Back up and Restore menu | all tables, `files` folder | AT-09 | 5 |
| R-10 | US-8 | `ImportService`, `sanitise_filename`, `path_guard`, `build_match`, backup verifier | `item`, backup file | AT-10 | 4, 5 |
| R-11 | US-7 | `installer\fieldnotes.nsi`; `scripts\package.ps1` | none | AT-11 | 6 |
| R-12 | US-13 | `check.ps1`, `asan.ps1`, `analyze.ps1`, `tidy.ps1` | none | AT-12 | 1, 5 |
| R-13 | US-14 | logging setup; Settings, Open log folder | log files | AT-13 | 2, 5 |
| R-14 | US-11 | Undo; Ctrl+Z | `item` | AT-14 | 6 |
| R-15 | US-10 | `ExportService`; Export collection menu | `collection`, `collection_item`, `item`, `item_tag`, `attachment` | AT-15 | 6 |
| R-16 | US-3 | `AttachmentRepository`; Attach file dialog | `attachment`, `item` | AT-16 | 2, 3 |
| R-17 | US-9 | `CheckService`; Check library menu; `--check` | `item`, `files` folder | AT-17 | 5 |
| R-18 | US-12 | `InstanceLock`; `fieldnotes-cli.exe`; exit codes | `library.lock` | AT-18 | 1, 5 |

## 12. Verification

### 12.1 What you record

Record every result in `docs\verification.md`: one table with columns Id, Command or steps, Result, Date. Rows: AT-01 to AT-18, NF-1 to NF-7, D-01 to D-13. Run commands from the repository root. In this section `fl_tools`, `fieldnotes` and `fieldnotes-cli` mean the programs `build\windows\out\fl_tools.exe`, `build\windows\out\fieldnotes.exe` and `build\windows\out\fieldnotes-cli.exe`; build Release first with `cmake --build --preset windows-release`.

### 12.2 How each NFR is measured

| Id | Procedure (exact) |
|----|-------------------|
| NF-1 | In a normal PowerShell run `cmake --build --preset windows-release`, then 5 times: `Start-Process build\windows\out\fieldnotes.exe -ArgumentList '--library','C:\fl-demo\lib20k'`, wait for the window, close it, and read the last `startup ready ms=` line from `%LOCALAPPDATA%\FieldnotesLibrary\logs\fieldnotes.log`. Median of the 5 values below 2 000 |
| NF-2 | Run the Release app as in NF-1, do the browsing steps of the table in 4.2, then `Get-Process fieldnotes \| Select-Object Id, @{n='MB';e={[math]::Round($_.WorkingSet64/1MB)}}`. MB below 250 |
| NF-3 (kill test) | 1. `fl_tools gen-files --out C:\fl-demo\files2000 --count 2000 --duplicates 100 --seed 20261208` (skip this step when D-02 already created that folder: the command refuses a non-empty folder). 2. Start `fieldnotes.exe --library C:\fl-demo\kill`, import `C:\fl-demo\files2000`. 3. When "Processed" is at least 300 (then 900, then 1 500 in the next runs), run in a second PowerShell `Get-Process fieldnotes` to read the Id and then `Stop-Process -Id <id> -Force`. 4. Run `build\windows\out\fieldnotes-cli.exe --check --library C:\fl-demo\kill`; expect `Database: ok` and exit code 0 (`$LASTEXITCODE`). 5. Start the app again on that library and read the log line `import run <id> marked interrupted`. 6. `Remove-Item -Recurse -Force C:\fl-demo\kill` before the next run |
| NF-4 | `cmake --build --preset windows-ci-debug --clean-first`; the last lines contain `0 Warning(s)` and `0 Error(s)` |
| NF-5 | In the repository run `cmake --build --preset windows-debug`, then `OpenCppCoverage --sources "$PWD\src\common" --sources "$PWD\src\core" --sources "$PWD\src\sqlite" --export_type "html:coverage" -- build\windows\out\fl_tests.exe`; open `coverage\index.html` and write the total percentage into `docs\verification.md` |
| NF-6 | Press F3 in the Release app during the import of the 2 000-file tree; read "max frame ms" at the end of the import; it stays below 100 |
| NF-7 | `build\windows\out\fl_tools.exe bench-search --library C:\fl-demo\lib20k --runs 20`; both medians below 100 |

### 12.3 Demo script (10 minutes)

| Step | Action (exact input) | Expected result |
|------|----------------------|-----------------|
| D-01 | `scripts\check.ps1` | Last line `CHECK OK` |
| D-02 | `fl_tools gen-files --out C:\fl-demo\files2000 --count 2000 --duplicates 100 --seed 20261208` | `gen-files: files=2000 bytes=1113088000 duplicates=100` |
| D-03 | `build\windows\out\fieldnotes.exe --library C:\fl-demo\demo` | Window opens with `0 items` |
| D-04 | File, Import folder..., choose `C:\fl-demo\files2000`, Start. Click Cancel when Processed shows 1 000 or more | Status `cancelled` within 1 second; the item count is a multiple of 100 |
| D-05 | Import the same folder again and let it finish | With N = the item count after the cancel (for example 1 000): `Imported` is 1 900 minus N (900), `Duplicates` is 100 plus N (1 100); the list shows `1900 items` |
| D-06 | Quit. `fl_tools gen-library --out C:\fl-demo\lib20k --items 20000 --seed 20261208`, then start the app with `--library C:\fl-demo\lib20k` | `gen-library: items=20000 notes=14000 files=6000 tags=30 collections=10`; window shows `20000 items` |
| D-07 | Type `weaver 1974` into the search box | `5 results` or more; the snippet of each planted note reads `The [weaver] described the loom in [1974]. Interview <i> of 5.`; F3 shows a last query time below 100 ms |
| D-08 | Select the first result, change its title to `Weaver interview (edited)`, wait 2 seconds, quit, start again, search `edited` | The note is found with the new title |
| D-09 | Add the tag `demo` to it and add it to a new collection `Demo` | Left panel shows `demo` with 1 and `Demo` with 1 |
| D-10 | Quit. `fl_tools gen-files --out C:\fl-demo\files200 --count 200 --duplicates 10 --seed 20261208`, start the app with `--library C:\fl-demo\small`, import it (190 items), File, Back up library..., save `C:\fl-demo\small.flbk`; delete one item; File, Restore library..., choose the file | Backup message shows 190 items; after restore the list shows `190 items` and `library.db.bak` exists in the library folder |
| D-11 | File, Check library | `Database: ok`, `Missing files: 0`, `Unreferenced files: 0` |
| D-12 | In a Developer PowerShell: `scripts\asan.ps1`, `scripts\analyze.ps1`, `scripts\tidy.ps1` | `ASAN OK`, `ANALYZE OK (0 warnings)`, `TIDY OK (0 findings)` |
| D-13 | `scripts\package.ps1`, then `Start-Process dist\fieldnotes-setup-1.0.0.exe -ArgumentList '/S' -Wait`, start from the Start menu, run `& "$env:LOCALAPPDATA\Programs\FieldnotesLibrary\fieldnotes-cli.exe" --version`, then uninstall from Settings, Apps | `PACKAGE OK ...`; the app starts; the version line `Fieldnotes Library 1.0.0`; after the uninstall the folder `%LOCALAPPDATA%\Programs\FieldnotesLibrary` is gone |

### 12.4 Test data tools (`fl_tools`)

All commands exit 0 on success, 1 on a runtime failure, 64 on a bad command line. A target folder that exists and is not empty makes the command exit 1 with `target folder is not empty`.

**`gen-library --out <folder> --items <n> --seed <s>`**: creates a new library at `<folder>` (schema 2, through the real repositories) and prints `gen-library: items=<n> notes=<x> files=<y> tags=30 collections=10`. Use one `std::mt19937_64(seed)` and the expression `rng() % k` for every random choice (not `std::uniform_int_distribution`, whose results differ between standard libraries).

| Aspect | Rule |
|--------|------|
| Kind | Item `i` (1 to n) is a note when `i % 10` is 0 to 6, otherwise a file: with n = 20 000, 14 000 notes and 6 000 files |
| Planted notes | Items 1 to 5: title `Weaver village interview 1974 (<i>)`, body `The weaver described the loom in 1974. Interview <i> of 5.`, tag `weaver` |
| Vocabulary | Real words (40): weaver, loom, village, harvest, market, river, school, church, well, festival, mill, bridge, orchard, shepherd, winter, spring, recipe, song, story, memory, grandmother, grandfather, farm, road, kitchen, workshop, ferry, mountain, valley, boat, fishing, garden, cheese, bread, wool, dye, basket, pottery, wedding, flood. Synthetic words: `w` plus 4 digits, 0000 to 4999 |
| Note title | Real word 1 capitalised, a space, real word 2, a space, a year from 1950 to 1999 |
| Note body | `60 + rng % 341` words (60 to 400); each word is a real word with probability 10 percent, otherwise synthetic; one year token (1950 to 1999) at a random position |
| File item | `original_name` `item-<i>.<ext>` with ext by `i % 4`: 0 `wav`, 1 `jpg`, 2 `txt`, 3 `pdf`; `title` `item-<i>`; `size_bytes` = `1024 + rng % 52428800`; `content_hash` = SHA-256 hex of the ASCII text `seed-<seed>-item-<i>`; `rel_path` from the hash; the stored files are not created (so `--check` on this library reports missing files, which is expected) |
| Times | `created_at` = `modified_at` = 1 767 225 600 000 + `i` x 60 000 ms |
| Tags | 30 tags named by the first 30 real words; each item i from 6 on gets `rng % 4` tags (0 to 3): draw `rng % 30` repeatedly and skip a value already drawn for this item until the count is reached |
| Collections | `Village A` to `Village J`; each item joins collection number `rng % 11` (0 to 9) or none when 10 |
| Attachments | Each note with `i % 50 == 0` and `i + 7 <= n` is attached to file item `i + 7` |

Tests assert only the counts above and that `weaver 1974` finds at least 5 hits.

**`gen-files --out <folder> --count <n> --duplicates <d> --seed <s>`**: creates `village-01` to `village-<ceil(n/100)>`, each with up to 100 files `item-<KKKK>.<ext>` (KKKK = zero-padded index k, 0 to n-1; village number = `k / 100 + 1`). Unique files are k = 0 to n-d-1; file k at or above n-d has the bytes and extension of file `k - (n-d)`. Type of a unique file by `k % 20`: 0 to 14 `txt` of 2 048 bytes, 15 to 17 `jpg` of 204 800 bytes, 18 and 19 `wav` of 5 242 880 bytes. Bytes of file k come from `std::mt19937_64(seed + k)`: each `rng()` output written as 8 bytes little endian. Prints `gen-files: files=<n> bytes=<total> duplicates=<d>`. Totals: n = 2 000, d = 100 gives bytes 1 113 088 000; n = 200, d = 10 gives 100 218 880.

**`gen-hostile --out <folder> [--hold-locked]`**: creates `zero.txt` (0 bytes), `big.bin` (2 147 483 649 bytes: create the file and set its length with `SetEndOfFile`; nothing is written, the content is zeros), `café – 1974.txt` (the 11 bytes `hello world`), `a b.TXT` (the 13 bytes `hello world 2`), `locked.txt` (5 bytes `lock!`), `Thumbs.db` (3 bytes `abc`). With `--hold-locked` it first prints `gen-hostile: files=6 junction=manual`, then keeps `locked.txt` open with no sharing and prints `holding locked.txt; press Enter to release`; it keeps running, so create the junction in a second PowerShell. Create the junction yourself once the folder exists: `cmd /c mklink /J "C:\fl-demo\hostile\loop" "C:\fl-demo\hostile"` (use the folder you passed to `--out`). Without `--hold-locked` it prints `gen-hostile: files=6 junction=manual` and exits. `big.bin` needs 2 GiB of free disk space.

Expected import of this folder with `locked.txt` held: `total_found=7` (six files and the junction), `imported=2` (`café – 1974.txt` with title `café – 1974` and `a b.TXT` with title `a b`, original name kept, stored extension `.txt`), `skipped_other=5` (empty, too_large, unreadable, ignored_name, link).

**`bench-search --library <folder> --runs <n>`**: runs each benchmark query `<n>` times (first page of 50 plus the total count, sort `modified`, no filter) and prints one line per query: `bench-search: query="weaver 1974" runs=20 hits=<h> median_ms=<x.x> p95_ms=<x.x>` and the same for `query="weaver"`. Exit 0 when both medians are below 100.0, otherwise 1. Timing uses `std::chrono::steady_clock`.

**SHA-256 test vectors (NIST, FIPS 180-4 examples)**: input `abc` gives `ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad`; the empty input gives `e3b0c44298fc1c149afbf4c8996fb92427ae41e4649b934ca495991b7852b855`; `abcdbcdecdefdefgefghfghighijhijkijkljklmklmnlmnomnopnopq` gives `248d6a61d20638b8e5c026930c3e6039a33ce45964ff2167f6ecedd419db06c1`; one million `a` characters fed in chunks of 1 000 bytes give `cdc76e5c9914fb9281a1c7e284d73e67f1809a48a497200e046d39ccc7112cd0`.

### 12.5 Hostile inputs (AT-10)

| Case | Expected |
|------|----------|
| Import folder from `gen-hostile` with `locked.txt` held | Counters of 12.4; no crash; `files\` contains exactly 2 stored files |
| Import a one-file folder after the test created a regular file named `files\<hh>` (`<hh>` = first 2 hex digits of that file's hash) | The batch cannot create `files\<hh>\`: the run ends `failed` with `error_text` = the `io_error` text of 9.15, `item` has no new row, `files\tmp` is empty |
| Title `'); DROP TABLE item;--` through `add_note` | Stored verbatim; `SELECT count(*) FROM item` still works |
| Queries `"`, `AND`, `foo*bar`, `NEAR(`, `(`, `)`, `-`, `^`, `:`, 200 bytes of `a`, 201 bytes of `a`, `"a" OR "b"` | Success with a result (0 or more hits) for all except the 201-byte text, which returns `invalid_argument` |
| `sanitise_filename` and `path_guard` tables of 9.13 | Every row matches |
| Backup with an entry path `files/../../evil`, a path with uppercase hex, a duplicate path, a wrong trailer, a truncated file | `backup_invalid` each time; the live library is unchanged |
| `settings.json` with `library_root` `\\server\share\lib` | `path_rejected` (unit test of `drive_is_fixed`: a path starting with `\\` is rejected without a Windows call) |
| `Open` on a file item whose extension is `exe` | `open_denied` |
| Title and file name with 4-byte UTF-8 characters, cut at 200 bytes | The cut never splits a character |

## 13. Grading rubric

Score each criterion 1 to 5 (2 and 4 are between the descriptors); points = weight x score / 5. Weights add up to 100.

| Criterion | Weight | Beginner (1) | Solid (3) | Excellent (5) |
|-----------|--------|--------------|-----------|---------------|
| Correctness | 20 | 9 or fewer of the 13 Must acceptance tests (AT-01, 02, 03, 04, 06, 07, 08, 09, 10, 11, 12, 16, 18) pass | All 13 Must tests pass | All 18 tests pass and at least 3 extra regression tests exist for bugs you found |
| Design | 15 | `fl_ui` code calls SQLite, or `fl_core` includes a GUI or Windows header | The boundary check passes and the dependency arrows of diagram 5 are respected | Plus an ADR for each of the first 6 decisions with an as-built note, and every service has a fake or test double used in at least one test |
| Memory and C++ quality | 15 | `new`, `delete`, `malloc` or `fopen` appears in your code | clang-tidy reports 0 findings with the given `.clang-tidy` and every handle has an RAII owner | Plus rule of zero or documented rule of five on every class that owns something, `[[nodiscard]]` on every `Result` returning function, no suppression without a written reason |
| Concurrency | 10 | The window freezes during import (F3 shows 100 ms or more) | NF-6 passes and cancel meets AT-04 | Plus a stress test that starts and cancels 200 imports in a row on a small tree with no ASan report and no leaked thread |
| Security and safety | 10 | At least one threat of section 10 has no test | AT-10 and AT-09 pass | Plus a table-driven test for every parser (`build_match`, the backup reader, `settings.json` loading) with at least 10 hostile inputs each |
| Tests and analysis | 10 | Fewer than 25 test cases | At least 40 test cases, `scripts\check.ps1`, `asan.ps1`, `analyze.ps1`, `tidy.ps1` all succeed | Plus the NF-5 coverage number is 70 percent or higher and a regression test exists for each bug fixed after week 2 |
| Operations and packaging | 10 | Runs only from the build folder | AT-11 passes and the `.sha256` file verifies with `Get-FileHash` | Plus a clean-machine check with `dumpbin /dependents` recorded, and the log rotation test AT-13 passes |
| Docs and polish | 10 | README with build steps only | README, the diagrams of `docs\diagrams` updated to the as-built design, a one-page user guide, `THIRD_PARTY_NOTICES.md` | Plus `docs\verification.md` complete (all AT, NF and D rows with dates) and keyboard shortcuts of 9.7 all working |

## 14. Stretch goals

Ranked from easier to harder; each has a done-check.

1. Dark and light theme switch stored in `settings.json` (`"theme"`): done when the choice survives a restart.
2. Keyboard shortcut for every menu command, listed in About: done when each command works without the mouse.
3. Persistent undo across sessions in a table `edit_history`: done when Ctrl+Z works after a restart for the last 20 edits.
4. Export a collection as a static HTML site with escaped text: done when a note containing `<script>` shows as text.
5. Thumbnails for `jpg` and `png` generated by a low-priority job with a 64 MiB cache: done when Cancel stops the job within 1 000 ms.
6. Encrypt the library with SQLCipher or a password-derived key; write down key handling and the recovery story: done when a wrong password opens nothing and a backup still restores.
7. libFuzzer harness for the backup reader with MSVC `/fsanitize=fuzzer`, 10 minutes with a seed corpus: done when the run ends with no crash and the corpus is committed.
8. Sign the installer and `fieldnotes.exe` with `signtool` and document the update-check design (document only): done when `Get-AuthenticodeSignature` shows `Valid`.
9. Port `fl_common`, `fl_core`, `fl_sqlite` to Linux and build them with GCC and Clang in WSL Ubuntu: done when `fl_tests` for those modules pass there.

## 15. References and hints

**Traps**

- Sharing one `sqlite3*` between threads: give each thread its own connection (section 7.2).
- Touching ImGui or SDL from the worker thread: send events instead.
- `PRAGMA foreign_keys` is off by default and must be set on every connection.
- `std::filesystem::path` to UTF-8: use `u8string()`; test the file `café – 1974.txt`.
- A `jthread` that outlives the objects it references: the `JobRunner` owns the data the job needs, or shares it with `std::shared_ptr`.
- Large ImGui text buffers on the stack: allocate them on the heap.
- Debug and Release share one output folder per preset (6.4): rebuild before you measure.
- vcpkg libraries built without ASan cause `LNK2038 mismatch detected for 'annotate_string'`: the `FL_SANITIZE` block of 6.5 already defines the macros that avoid it.

**Code101 lessons to keep open**

| Need | Lesson |
|------|--------|
| Keys and relationships | [Databases 101 lesson 06](../../../tutorials/databases/101-zero-to-hero/phase-2-shaping-data/06-keys-and-relationships.md) |
| Schema design | [Databases 101 lesson 09](../../../tutorials/databases/101-zero-to-hero/phase-3-designing/09-good-design.md) |
| Transactions | [Databases 101 lesson 10](../../../tutorials/databases/101-zero-to-hero/phase-3-designing/10-transactions.md) |
| Indexes and EXPLAIN | [Databases 101 lesson 11](../../../tutorials/databases/101-zero-to-hero/phase-3-designing/11-indexes-and-explain.md) |
| RAII and smart pointers | [C++ 101 lessons 09 and 10](../../../tutorials/cpp/101-zero-to-hero/phase-3-real-programs/09-classes-and-raii.md) |
| `tl::expected` | [C++ 201 lesson 06](../../../tutorials/cpp/201-hero-to-super-hero/phase-2-tools-and-quality/06-errors-exceptions-and-expected.md) |
| vcpkg and presets | [C++ 201 lesson 07](../../../tutorials/cpp/201-hero-to-super-hero/phase-2-tools-and-quality/07-vcpkg-and-cmake-presets.md) |
| Catch2 and sanitizers | [C++ 201 lesson 08](../../../tutorials/cpp/201-hero-to-super-hero/phase-2-tools-and-quality/08-unit-tests-and-sanitizers.md) |
| SQLite wrappers | [C++ 201 lesson 09](../../../tutorials/cpp/201-hero-to-super-hero/phase-3-desktop-and-data/09-sqlite-from-cpp.md) |
| SDL3 and ImGui window | [C++ 201 lesson 10](../../../tutorials/cpp/201-hero-to-super-hero/phase-3-desktop-and-data/10-desktop-window-imgui.md) |
| A finished small app with the same stack | [C++ 201 lesson 11](../../../tutorials/cpp/201-hero-to-super-hero/phase-3-desktop-and-data/11-project-pocket-notes.md) |
| Threads and stop tokens | [C++ 301 lesson 04](../../../tutorials/cpp/301-super-hero-to-legendary/phase-2-concurrency-and-performance/04-threads-and-synchronisation.md) |
| clang-tidy, `/analyze`, hardening | [C++ 301 lesson 08](../../../tutorials/cpp/301-super-hero-to-legendary/phase-3-interop-and-production/08-enforcement-hardening-and-fuzzing.md) |
| Packaging | [C++ 301 lesson 09](../../../tutorials/cpp/301-super-hero-to-legendary/phase-3-interop-and-production/09-packaging-and-the-production-review.md) |
| Worked example of ASan and `/analyze` on this stack | [desktop-cpp capstone phase 5](../../desktop-cpp/tutorials/phase-5-ship/05-hardening-and-packaging.md) |

**Official references**

- CMake presets: https://cmake.org/cmake/help/latest/manual/cmake-presets.7.html
- CMake `InstallRequiredSystemLibraries`: https://cmake.org/cmake/help/latest/module/InstallRequiredSystemLibraries.html
- vcpkg manifest mode: https://learn.microsoft.com/en-us/vcpkg/concepts/manifest-mode
- Redistributing Visual C++ files: https://learn.microsoft.com/en-us/cpp/windows/redistributing-visual-cpp-files
- MSVC AddressSanitizer: https://learn.microsoft.com/en-us/cpp/sanitizers/asan
- MSVC `/analyze`: https://learn.microsoft.com/en-us/cpp/build/reference/analyze-code-analysis
- MSVC `/external` options: https://learn.microsoft.com/en-us/cpp/build/reference/external-external-headers-diagnostics
- clang-tidy: https://clang.llvm.org/extra/clang-tidy/
- SQLite WAL: https://www.sqlite.org/wal.html; FTS5: https://www.sqlite.org/fts5.html; `VACUUM INTO`: https://www.sqlite.org/lang_vacuum.html; pragmas: https://www.sqlite.org/pragma.html
- SDL3 file dialogs: https://wiki.libsdl.org/SDL3/SDL_ShowOpenFolderDialog, https://wiki.libsdl.org/SDL3/SDL_ShowOpenFileDialog, https://wiki.libsdl.org/SDL3/SDL_ShowSaveFileDialog
- Dear ImGui: https://github.com/ocornut/imgui
- Windows CNG hashing: https://learn.microsoft.com/en-us/windows/win32/seccng/creating-a-hash-with-cng
- `ShellExecuteW`: https://learn.microsoft.com/en-us/windows/win32/api/shellapi/nf-shellapi-shellexecutew
- `SHGetKnownFolderPath`: https://learn.microsoft.com/en-us/windows/win32/api/shlobj_core/nf-shlobj_core-shgetknownfolderpath
- Windows file names: https://learn.microsoft.com/en-us/windows/win32/fileio/naming-a-file
- NSIS documentation: https://nsis.sourceforge.io/Docs/
- spdlog: https://github.com/gabime/spdlog; Catch2 CMake integration: https://github.com/catchorg/Catch2/blob/devel/docs/cmake-integration.md
- NIST SHA-256 examples: https://csrc.nist.gov/projects/cryptographic-standards-and-guidelines/example-values; FIPS 180-4: https://csrc.nist.gov/pubs/fips/180-4/upd1/final
- OpenCppCoverage: https://github.com/OpenCppCoverage/OpenCppCoverage
- C++ Core Guidelines: https://isocpp.github.io/CppCoreGuidelines/CppCoreGuidelines

Licences: Dear ImGui, spdlog, nlohmann-json and fmt are MIT; SDL3 is zlib; SQLite is public domain; Catch2 is BSL-1.0; tl-expected is CC0. List each with its copyright notice in `THIRD_PARTY_NOTICES.md`.

## 16. Deliverables checklist

- [ ] Repository with the layout of 6.1, the root files of section 6 and the five scripts of 6.8.
- [ ] `README.md`: what it is, the tool table of 5.1, build, test, run, install, one screenshot.
- [ ] `docs\diagrams\`: the seven diagrams of this TDD updated to the as-built design.
- [ ] `docs\adr\ADR-001.md` to `ADR-006.md`: one per first six rows of the Decisions table, each with Context, Decision, and Consequences (what you observed).
- [ ] `docs\verification.md` with every AT, NF and D row filled (12.1).
- [ ] Tests: the names `AT-01` to `AT-18` exist in `fl_tests` (AT-03, AT-11, AT-12 and AT-18 are partly manual and are recorded in `verification.md`); the test count is recorded.
- [ ] `THIRD_PARTY_NOTICES.md` with every dependency, version and licence.
- [ ] `docs\USER-GUIDE.md` (one page): install, first start, import, search, backup and restore, uninstall, how to verify the installer with `Get-FileHash`.
- [ ] `dist\fieldnotes-setup-1.0.0.exe` and `dist\fieldnotes-setup-1.0.0.exe.sha256`.
- [ ] As-built notes: a copy of section 4 with each requirement marked met, missed or deferred, and why.
- [ ] A 10-minute demo recording or a live run of section 12.3.

## Glossary

| Term | Meaning |
|------|---------|
| ADR | Architecture decision record: one short page with context, decision and consequences |
| ASan | AddressSanitizer: compiler feature that reports out-of-bounds access and use-after-free at run time |
| bm25 | Ranking function of SQLite FTS5; a smaller value is a better match |
| CNG | Cryptography API: Next Generation, the Windows API that provides SHA-256 |
| Content-addressed | Named by the hash of the content |
| FTS5 | SQLite full-text search extension |
| `jthread` | `std::jthread`: a thread that joins in its destructor and carries a stop token |
| MoSCoW | Must, Should, Could priority labels |
| NSIS | Nullsoft Scriptable Install System, the installer tool |
| RAII | Resource acquisition is initialisation: an object owns a resource and releases it in its destructor |
| Reparse point | NTFS marker used by symbolic links and junctions |
| Stop token | `std::stop_token`: the cancel signal a `jthread` checks |
| vcpkg baseline | A vcpkg commit that fixes the version of every library |
| WAL | Write-ahead log: SQLite journal mode where readers do not block the writer |

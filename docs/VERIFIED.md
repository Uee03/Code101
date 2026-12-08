# What has been run and verified

Short answer: **the live count is in [VERIFY-STATUS.md](VERIFY-STATUS.md)**: it shows how many labs have a passing run (one Windows 11 machine), how many are failing and how many have never run. The Kotlin track (101 and 201) passed earlier and is being re-verified after it was restored on 2026-12-07 (its record entries were pruned while it was removed; the platform-authentik capstone stays removed, so its labs are not counted). The per-lesson record is generated from [verify-results.json](verify-results.json) every time `scripts/verify_labs.py` runs. It lists what is failing now, what is blocked, what passed but was edited since, what never ran, and every lesson that passed. This page explains what the numbers mean and keeps the history.

Where the passes come from (the same split is stored per lesson as its `source`; counts as first seeded on 2026-12-06):

| Source | Lessons | What it means |
|--------|--------:|---------------|
| earlier-run | 109 | Run 2026-11-23 and 2026-12-01: 101 of Python, C#, Web, Go, Rust, Docker and Databases (80), platform chapters 1 to 4, the four service backends (26) and three desktop chapters (see the tables below). |
| session-run | 163 | Run and watched while fixing the labs, 2026-12-02 to 2026-12-06: C++ 201, Python 201 and 301, C# 201 and 301, Web 301, Flutter 101 and 201, Angular (all levels), Docker 201 and 301, Authentik. Kotlin 101 and 201 were part of this group: they passed, their record entries were pruned while the track was removed on 2026-12-07, and they are being re-verified after the restore (the live state is in [VERIFY-STATUS.md](VERIFY-STATUS.md)). The platform-authentik capstone was part of this group too and stays removed, so the count here still includes it. These passed before results were recorded automatically. |
| maintainer-reported | 172 | Run by the maintainer on 2026-12-06 and reported as passing: C++ 101 and 301, Go 201 and 301, React, Design Patterns, System Architecture, Rust 201 and 301, Databases 201 and 301. The output was not seen by the assistant. |
| verifier | recorded from now on | Any lesson run with `scripts/verify_labs.py` is recorded with its time; this replaces the source above for that lesson. |

"Verified" means the lab's program or stack was run once in a clean temporary folder, and its output matched the lesson. It is a smoke test, not a test suite, and it was done on Windows only. The verifier compares the outputs a lesson marks as exact (and every line of code); other expected-output blocks, such as Docker progress lines, build messages and browser behaviour, are captioned "typical" or "not yet seen in a browser" because they were not compared. A lesson's front matter carries `verified: <date> on Windows 11, <tools>`; lessons that passed on the maintainer's own run say "(run by the maintainer)". Lessons that have never run keep `verified: not yet run` and the "Draft" notice.

Since 2026-12-07 the front matter and the "typical" captions are kept in step with the record by `python scripts/verify_state.py sync-front-matter` and `python scripts/add_draft_notice.py --remove`.

If a verified lesson fails for you, that is a bug: please [report it](../CONTRIBUTING.md). If a draft lesson fails, trust your tool's output, check [TROUBLESHOOTING.md](TROUBLESHOOTING.md), then report it.

## Keeping the record

- Run labs with `python scripts/verify_labs.py <filter>`. After each lesson the result is written to `docs/verify-results.json`; at the end `docs/VERIFY-STATUS.md` is rebuilt. `--static` runs are not recorded.
- A failing lesson keeps its failing step and first output line in the record, and its full output in `verify-logs/` (local, git-ignored), until a later run passes. A lesson that passed and was edited afterwards is listed as "changed since it passed".
- `python scripts/verify_state.py failing` prints what is failing; `python scripts/verify_state.py report` rebuilds the report.
- To record a pass you ran by hand: `python scripts/verify_state.py mark maintainer-reported <date> <path-filter>`.
- A lesson that could not start (a tool is missing, a host port is taken) is listed as blocked, not failed.

## Verified lessons (level 101, earlier-run)

| Track | Lessons | Environment used |
|-------|:-------:|------------------|
| [Python 101](../tutorials/python/101-zero-to-hero) | 12 | Windows 11, Python 3.15.2 |
| [C# 101](../tutorials/csharp/101-zero-to-hero) | 12 | Windows 11, .NET SDK 11.0.100 |
| [Web 101](../tutorials/web/101-zero-to-hero) (HTML, CSS, TypeScript) | 12 | Windows 11, smoke checks only |
| [Go 101](../tutorials/go/101-zero-to-hero) | 12 | Windows, Go 1.27.4 |
| [Rust 101](../tutorials/rust/101-zero-to-hero) | 12 | Windows 11, rustc and Cargo 1.100.0 (stable, MSVC) |
| [Docker 101](../tutorials/docker/101-zero-to-hero) | 8 | Windows 11, Docker 29.9.3, Compose 5.7.0 |
| [Databases 101](../tutorials/databases/101-zero-to-hero) (PostgreSQL) | 12 | Windows 11, Docker 29.9.3, Compose 5.7.0 |
| **Total** | **80** | |

Of these, only Python 101 phase 1 has had a beginner walk-through; the rest are verified (the code runs and the text matches the code) but not yet reviewed by a learner persona.

## Verified capstone chapters

| Capstone | Chapters | Environment used | Result recorded |
|----------|:--------:|------------------|-----------------|
| [platform](../capstones/platform/README.md) (contract, database, Keycloak, conformance script) | 4 | Windows 11, Docker 29.9.3, Compose 5.7.0, Keycloak 26.8.2, Python 3.15.2 | the conformance script itself was checked, including a negative test |
| [backend-python](../capstones/backend-python/README.md) | 5 | Python 3.15.2, Docker 29.9.3 | final phase passes conformance 18/18 |
| [backend-dotnet](../capstones/backend-dotnet/README.md) | 5 | .NET SDK 11.0.100, FastEndpoints 9.0.0, Docker 29.9.3 | final phase passes conformance 18/18 |
| [backend-go](../capstones/backend-go/README.md) | 7 | Go 1.27.4, Docker 29.9.3, curl 8.22.0 | final phase passes conformance 18/18 |
| [backend-rust](../capstones/backend-rust/README.md) | 5 | Rust 1.100.0, Docker 29.9.3 | final phase passes conformance 18/18 |
| **Total** | **26** | | |

## Verified on 2026-12-01 (desktop capstones, Windows only)

Built with MSVC 19.52 (Visual Studio 18 Build Tools), CMake 4.3.1 and vcpkg. Linux and macOS were not run.

| Capstone chapter | What ran | What did not |
|---|---|---|
| [desktop-c 01](../capstones/desktop-c/tutorials/phase-1-setup/01-setup-and-window.md) | Built at /W4 without warnings; the window opens and closes (exit code 0). All five phases also build and run, and a scripted Keycloak sign-in plus list, edit with If-Match and a real 412 conflict worked against the Python backend | ASan, `/analyze`, install and CPack, the exercises, and chapters 02 to 05 stay unverified |
| [desktop-cpp 01](../capstones/desktop-cpp/tutorials/phase-1-setup/01-setup-and-window.md) and [05](../capstones/desktop-cpp/tutorials/phase-5-ship/05-hardening-and-packaging.md) | All five phases build at /W4 without warnings; 20 of 20 Catch2 cases pass, also under MSVC ASan; `/analyze`, the CPack ZIP and the URL/TLS checks | No end-to-end run against Keycloak and a backend; chapters 02 to 04 stay unverified |

## Not verified (never run)

The labs below have no recorded run; [VERIFY-STATUS.md](VERIFY-STATUS.md) lists them by name.

| Group | State |
|-------|-------|
| C 101 and C 201 (23) | Written, not run, and **skipped on purpose**: the labs call `gcc` and we do not install a second compiler just for C (see [VERIFY.md](VERIFY.md)). |
| Ollama track | Removed on 2026-12-07 (user decision); it had been written but never run. |
| Supabase 101 and 201 tutorials | Removed on 2026-12-08 (user decision: the official docs cover it); they had been written but never run. The `backend-supabase` capstone stays. |
| Web 201 (12) | Written, not run. |
| Kotlin 101 and 201 (22) | Passed earlier (2026-12-02 to 2026-12-06), but the record entries were pruned while the track was removed; being re-verified after the restore with `python scripts/verify_labs.py source/kotlin`. |
| Capstone platform, phase-0 primers (4) | Written, not run. |
| Capstones backend-monolith (6), backend-microservices (7), backend-supabase (6) | Written, not run. |
| Client capstones: web-angular, web-react, mobile-flutter | Written, not run. Older run captures kept in their `evidence/` or `captures/` folders are historical and are not counted. |
| Desktop capstones: desktop-c chapters 02 to 05 (4), desktop-cpp chapters 02 to 04 (3) | Written; the code builds and runs (see above) but the chapters are not recorded as run. |
| Practice capstones (`_practice`) | Design documents only; there is no source code to run. |

Every written-but-not-run chapter, lesson, level or capstone lists what to check first on a real run in the matching `_STATE-<level>.md` (tracks) or `_STATE.md` (capstones).

## How this list was made

The earlier-run tables above come from counting the `verified:` line in the front matter of every lesson and capstone chapter (2026-12-01). The December 2026 passes are recorded in [verify-results.json](verify-results.json) (see "Keeping the record"). If you run a lesson successfully, record it with `verify_labs.py` or `verify_state.py mark`.

## Verify it yourself

See [VERIFY.md](VERIFY.md): what the verifier does, one command per not-yet-verified project, which tools are missing, and one script (scripts/verify_unverified.ps1) that runs them all without re-running anything on the verified list above. Supabase is left out on purpose. The Ollama track was removed on 2026-12-07.

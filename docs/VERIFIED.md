# What has been run and verified

Short answer: **109 of 563 lessons and capstone chapters were run**: 106 on 2026-11-23 and 3 more on 2026-12-01, all on one Windows 11 machine. Everything else is a **draft**: written from the official documentation by reading the code, never executed.

"Verified" means the lab's program or stack was run once in a clean temporary folder, and its output matched the lesson. It is a smoke test, not a test suite, and it was done on Windows only. A lesson counts as verified only when its front matter has a `verified: <date> ...` line; every other lesson has `verified: not yet run` and a "Draft" notice under its title.

If a verified lesson fails for you, that is a bug: please [report it](../CONTRIBUTING.md). If a draft lesson fails, trust your tool's output, check [TROUBLESHOOTING.md](TROUBLESHOOTING.md), then report it.

## Verified lessons (level 101)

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

## Not verified (drafts)

| Group | State |
|-------|-------|
| Level 201 and 301 of every track | Written, not run. |
| C 101 and C 201 | Written, not run, and **skipped on purpose**: the labs call `gcc` and we do not install a second compiler just for C (see [VERIFY.md](VERIFY.md)). |
| C++ 101 and 201 | Written, not run. |
| Angular, React, Flutter, Kotlin (all levels) | Written, not run. Unit tests are deliberately not part of these lessons. |
| Design Patterns, System Architecture, Ollama (all levels) | Written, not run. |
| Authentik (101 lesson, guide, platform-authentik capstone) | Written, not run. |
| Client capstones: web-angular, web-react, mobile-flutter, mobile-kotlin | Written, not run. Older run captures kept in their `evidence/` or `captures/` folders are historical and are not counted. |
| Desktop capstones: desktop-c chapters 02 to 05, desktop-cpp chapters 02 to 04 | Written; the code builds and runs (see above) but the chapters are not marked verified. |
| Supabase 101 and 201 | Written, not run. |
| Capstones backend-supabase, backend-monolith, backend-microservices | Written, not run. |
| Practice capstones (`_practice`) | Design documents only; there is no source code to run. |

Every written-but-not-run chapter, lesson, level or capstone lists what to check first on a real run in the matching `_STATE-<level>.md` (tracks) or `_STATE.md` (capstones).

## How this list was made

By counting the `verified:` line in the front matter of every lesson and capstone chapter (2026-12-01). If you run a draft lesson successfully, a pull request that records your date and tool versions in its front matter is welcome.

## Verify it yourself

See [VERIFY.md](VERIFY.md): what the verifier does, one command per not-yet-verified project, which tools are missing, and one script (scripts/verify_unverified.ps1) that runs them all without re-running anything on the verified list above. Ollama and Supabase are left out on purpose.

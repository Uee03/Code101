# Verify the code yourself (no AI tokens needed)

This page is for running the real verifier on your own computer. It covers only what is **not yet verified** (see [VERIFIED.md](VERIFIED.md)); it never re-runs the lessons that already passed. Supabase and everything written in C are left out on purpose.

## What verification does

The verifier is `scripts/verify_labs.py`. For every lab (a lesson's folder under `source/` or `capstones/*/source/`) it reads that lab's `verify.json` and does this:

1. **Copies the lab into a fresh temporary folder** (`code101-...` in your temp directory, deleted afterwards). The repository is never edited and `verified:` lines are never changed.
2. **Checks the tools.** Every tool named in `requires` (for example `docker`, `node`, `cmake`) must be on your `PATH`. A missing tool makes the lab **UNVERIFIED**, not failed.
3. **Runs the steps** from `verify.json` once, in order: install or restore packages, build, run the program with a small input, start a server in the background and probe it, run the exercise solution. Each step has an expected exit code and, where the lesson shows output, an expected text.
4. **Always runs the cleanup** (stop servers, `docker compose -p code101-verify-... down -v --remove-orphans`), even when a step fails.
5. **Compares the lesson text with the code.** Every expected output must appear in the lesson, and every non-blank line of every file in `code/` must appear in the lesson text. This is the part that catches copy slips.
6. **Prints one line per lab:** `PASS`, `FAIL` (with the reason) or `UNVERIFIED`, and a total such as `12 passed, 0 static-checked (not run), 1 failed, 0 unverified (missing tools)`.

It is a **smoke test**: it proves the environment works and the code runs once on small input. It is not a unit-test suite, a browser test or a security test. It does not click in a window, sign in with a browser, or measure speed. Anything like that stays marked `[manual]` in the capstone TDDs.

What it **changes on your computer:** it downloads and installs packages into the temporary folder and your normal caches (`npm`, `cargo`, `nuget`, `pip`, vcpkg binary cache, Docker images), and it starts and removes Docker containers. It does not install tools system-wide.

On 2026-12-01 `python scripts/verify_labs.py --static` reported 0 failed, so lesson text and code agreed everywhere. The platform-authentik capstone was removed on 2026-12-07 (the Kotlin track was removed and put back the same day), so the number of labs has changed; run the command for the current count. A real run can still fail for real reasons (a command, a version, a missing tool, a port).

## Before you start

- **Close other stacks.** Capstone and Authentik labs use host ports 8000, 8180, 5432 and 9000. Your own `quicksummary` project also uses 8180 and 9000: stop it first (`docker compose down` in that project) or those labs fail on a port clash.
- **Start Docker Desktop** and wait until `docker info` works, for the Docker, Databases, Authentik and capstone entries.
- **Leave the computer alone** for the long ones. Each step has a time limit in `verify.json` (the longest are 90 minutes for a first vcpkg build); the real time depends on downloads.
- **Run static first** (seconds, free): `python scripts/verify_labs.py --static` for everything, or add a filter. It must report `0 failed` before a real run is worth the time, because a real run also compares the lesson text with the code. The reason is printed under each `FAIL`.

## The easy way: one script

From the repository root in PowerShell:

```powershell
.\scripts\verify_unverified.ps1 -List                 # show the plan and any missing tools; runs nothing
.\scripts\verify_unverified.ps1 -Group light          # languages, Angular, React
.\scripts\verify_unverified.ps1 -Group docker         # Docker, Databases, Authentik
.\scripts\verify_unverified.ps1 -Group mobile         # Flutter, Kotlin
.\scripts\verify_unverified.ps1 -Group capstones      # capstone stacks and apps
.\scripts\verify_unverified.ps1 -Only c-201,go-201    # chosen entries
.\scripts\verify_unverified.ps1 -Skip docker-301      # everything except these
```

It puts Visual Studio's CMake, Ninja, vcpkg and the MSVC environment on `PATH` for the run, runs one filter per entry, writes `verify-logs\<name>.txt` and `verify-logs\SUMMARY.txt`, installs the small missing tools temporarily (see below) and carries on after a failure. If Docker is off, the Docker and capstone entries are skipped with a warning.

## The manual way: one command per project

Run from the repository root. Run one command at a time (several filters in one command are OR-ed together). Every command below is the same as one script entry.

### Languages and web

| Project | Command | Needs |
|---|---|---|
| C++ 101 | `python scripts/verify_labs.py source/cpp/101` | CMake, a C++ compiler |
| C++ 201 | `python scripts/verify_labs.py source/cpp/201` | CMake, ctest, vcpkg (first build is slow) |
| C++ 301 | `python scripts/verify_labs.py source/cpp/301` | CMake, ctest, vcpkg |
| Python 201 | `python scripts/verify_labs.py source/python/201` | Python, uv, Docker |
| Python 301 | `python scripts/verify_labs.py source/python/301` | Python |
| C# 201 | `python scripts/verify_labs.py source/csharp/201` | .NET SDK, Docker, curl |
| C# 301 | `python scripts/verify_labs.py source/csharp/301` | .NET SDK |
| Go 201 | `python scripts/verify_labs.py source/go/201` | Go, Docker |
| Go 301 | `python scripts/verify_labs.py source/go/301` | Go, buf, protoc-gen-go, protoc-gen-go-grpc |
| Rust 201 | `python scripts/verify_labs.py source/rust/201` | Cargo |
| Rust 301 | `python scripts/verify_labs.py source/rust/301` | Cargo |
| Web 201 | `python scripts/verify_labs.py source/web/201` | Node, npm, Python, Docker |
| Web 301 (Angular and React parts) | `python scripts/verify_labs.py source/web/301` | Node, npm, Python |
| Software Design | `python scripts/verify_labs.py source/design/` | .NET SDK, Python (the diagram lessons need nothing) |
| Angular (101, 201) | `python scripts/verify_labs.py source/angular/` | Node, npm |
| React (101, 201) | `python scripts/verify_labs.py source/react/` | Node, npm, Python |
| Flutter (101, 201) | `python scripts/verify_labs.py source/flutter/` | Flutter, Dart, Python, Android SDK |
| Kotlin (101, 201) | `python scripts/verify_labs.py source/kotlin/` | JDK, Android SDK (the verifier lends the Gradle wrapper from `scripts/gradle-wrapper`) |

### Docker, databases, identity

| Project | Command | Needs |
|---|---|---|
| Docker 201 | `python scripts/verify_labs.py source/docker/201` | Docker |
| Docker 301 | `python scripts/verify_labs.py source/docker/301` | Docker, kubectl, kind, helm, Python |
| Databases 201 | `python scripts/verify_labs.py source/databases/201` | Docker (port 5432 free) |
| Databases 301 | `python scripts/verify_labs.py source/databases/301` | Docker (port 5432 free) |
| Authentik lesson | `python scripts/verify_labs.py source/authentik/` | Docker (port 9000 free) |

### Capstones (not yet verified)

These start Docker stacks and share ports, so run them one after another, never at the same time.

| Capstone | Command | Needs |
|---|---|---|
| backend-monolith | `python scripts/verify_labs.py capstones/backend-monolith/` | Docker, .NET SDK |
| backend-microservices | `python scripts/verify_labs.py capstones/backend-microservices/` | Docker, .NET SDK |
| web-angular | `python scripts/verify_labs.py capstones/web-angular/` | Docker, Node, npm, Python |
| web-react | `python scripts/verify_labs.py capstones/web-react/` | Docker, Node, npm, Python |
| mobile-flutter | `python scripts/verify_labs.py capstones/mobile-flutter/` | Flutter, Dart, Python, Android SDK |
| desktop-cpp, chapters 02 to 04 only | `python scripts/verify_labs.py capstones/desktop-cpp/source/phase-2 capstones/desktop-cpp/source/phase-3 capstones/desktop-cpp/source/phase-4` | CMake, vcpkg, Python (chapters 01 and 05 already verified) |

For `desktop-cpp` the verified chapters (01 and 05) stay as they are; that is why that row lists phases instead of the whole capstone. Run the C++ rows from a Visual Studio developer shell, or use the script, which sets that up for you.

## Not included on purpose

- **Already verified, never re-run:** Python, C#, Web, Go, Rust, Docker and Databases at level 101; the `platform`, `backend-python`, `backend-dotnet`, `backend-go` and `backend-rust` capstones; `desktop-c` chapter 01 and `desktop-cpp` chapters 01 and 05 (see [VERIFIED.md](VERIFIED.md)).
- **Supabase** (`capstones/backend-supabase/`). The Ollama track was removed on 2026-12-07 and the Supabase tutorial track on 2026-12-08.
- **Everything written in C:** C 101, C 201 and the `desktop-c` capstone. Their labs call `gcc` by name and we decided not to install a second compiler just for them (see the last section). C++ is not affected.

## Tools that were missing on this computer

These tools were not on `PATH` when these notes were written. **You do not need to install them by hand any more:** `python scripts/verify_labs.py` (and the runner script) now look in the project's `.tools` folder and in Go's `bin` folder, and when a lab needs `uv`, `buf`, `protoc-gen-go`, `protoc-gen-go-grpc`, `kind` or `helm` and it is missing, they install it into `.tools` first (a minute or two the first time; needs Python and, for the Go tools, Go). A lab ends as **UNVERIFIED** only if that install fails or the tool is not one of these. `.tools` is git-ignored; delete it any time with `Remove-Item .tools -Recurse -Force`. The table shows what is installed and how to do it by hand.

| Missing tool | Affects | What the script does | Do it by hand |
|---|---|---|---|
| `uv` | Python 201 | Creates `.tools\venv` (a Python virtual environment in this project) and runs `pip install uv` in it | `python -m venv .tools\venv` then `.tools\venv\Scripts\python -m pip install uv`, then put `.tools\venv\Scripts` on `PATH` for that terminal |
| `buf`, `protoc-gen-go`, `protoc-gen-go-grpc` | Go 301 | `go install` into `.tools\bin` | `$env:GOBIN = "$PWD\.tools\bin"` then `go install github.com/bufbuild/buf/cmd/buf@latest`, `go install google.golang.org/protobuf/cmd/protoc-gen-go@latest`, `go install google.golang.org/grpc/cmd/protoc-gen-go-grpc@latest`, then `$env:PATH = "$PWD\.tools\bin;$env:PATH"` |
| `kind`, `helm` | Docker 301 | `go install` into `.tools\bin` | `go install sigs.k8s.io/kind@latest` and `go install helm.sh/helm/v4/cmd/helm@latest` (same `GOBIN` and `PATH` as above). Or system-wide: `winget install Kubernetes.kind` and `winget install Helm.Helm` |
| `cmake`, `ctest`, `vcpkg`, MSVC | C++ 101 to 301, desktop-cpp | Puts the copies bundled with Visual Studio Build Tools on `PATH` and loads the MSVC environment for the run | Open a "Developer PowerShell for VS", or run the script. If vcpkg complains, clone the full repository (`git clone https://github.com/microsoft/vcpkg`) and set `VCPKG_ROOT` to it |

The installs above were tried on this computer (uv 0.13.11, buf 1.75.0, kind 0.33.0, helm 4.3). The runner script deletes `.tools` when it finishes (add `-KeepTools` to keep it, or `-NoTools` to skip installing); a plain `python scripts/verify_labs.py ...` command keeps it, so the next run is faster.

### Why the C labs are skipped

Visual Studio's compiler is MSVC (`cl`), a different compiler from `gcc`. The C lessons teach and run `gcc` commands such as `gcc -std=c17 -Wall -Wextra -o app main.c`, and their expected warnings and messages are gcc's, so all 28 C labs (C 101, C 201 and the `desktop-c` capstone) call `gcc` by name and MSVC cannot run them. We decided not to install another compiler only for C, so C is **not verified by running** and is left out of every command here. The C++ labs are different: they use CMake, MSVC and vcpkg, which Visual Studio provides.

What C does have: the free static check (`python scripts/verify_labs.py --static source/c/`), and chapter 01 of `desktop-c`, which was built with MSVC and run by hand (see [VERIFIED.md](VERIFIED.md)). If you ever want C verified, install gcc (for example MSYS2 or WinLibs) and run `python scripts/verify_labs.py source/c/101` and `source/c/201`.

## Reading the results

- `PASS` means every step ran and every check matched. `UNVERIFIED` means a tool was missing. `FAIL` prints the reason under the lab: a step that exited wrongly, a missing expected text, or lines of code that the lesson text does not contain.
- The log of the script run is `verify-logs\<name>.txt` (git-ignored). The summary is `verify-logs\SUMMARY.txt`.
- A passing run does **not** change any file. To record it, set the lesson's front matter to `verified: <date> on <your OS>, <tool versions>` and remove the draft notice under its title. If you want that done for you from the logs, it is a small job to ask an assistant to do.

## Clean up after a failed or stopped run

The verifier cleans up after itself, but if you press Ctrl+C in the middle:

```powershell
docker ps -a --filter "name=code101-verify"            # leftover containers
docker compose ls                                      # leftover compose projects
docker compose -p <name> down -v --remove-orphans      # remove one project
docker network ls                                      # look for code101-verify-* and tasksteams-net
```

Temporary folders named `code101-*` in your temp directory can be deleted by hand.

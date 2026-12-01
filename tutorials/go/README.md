# Go: Zero to Hero, Hero to Super Hero, Super Hero to Legendary

Three levels on one language: 101 teaches Go from zero, 201 builds a tested `net/http` API with Postgres and JWT in a container, 301 covers concurrency patterns, profiling, clean architecture, gRPC, observability and release engineering. Pick the level that fits you; the order is your choice. Every lesson shows all files, so you can type everything yourself; the source is optional.

> **Status: 101 was run, 201 and 301 were not.** The 12 lessons of 101 carry `verified: 2026-11-23 on Windows, Go 1.27.4` in their front matter. All 10 lessons of 201 and all 9 of 301 say `verified: not yet run`: they were written from the official documentation by reading the code and carry a draft notice. If your tool prints something different, trust your tool and report it. Details: [docs/VERIFIED.md](../../docs/VERIFIED.md).

Recommended background (not a gate): 101 needs nothing; 201 helps if you finished 101 (functions, structs, interfaces, errors, packages); 301 helps if you finished 201 and want to follow the [backend-go capstone](../../capstones/backend-go/README.md) too.

## Levels and lessons

### 101 Zero to Hero (12 lessons, about 9.5 h)

For complete beginners from any field. Start at 01 and work in order.
Minimum Go 1.22.0; verified on Windows with Go 1.27.4. Standard library only.

Finished 101? Continue with [Go 201: Hero to Super Hero](201-hero-to-super-hero/README.md).

| Lesson | Read | Phase | Time |
|---|---|---|---|
| 01 | [Hello, Go](101-zero-to-hero/phase-1-foundations/01-hello-go.md) | foundations | 60 min |
| 02 | [Variables and types](101-zero-to-hero/phase-1-foundations/02-variables-and-types.md) | foundations | 35 min |
| 03 | [Input and math](101-zero-to-hero/phase-1-foundations/03-input-and-math.md) | foundations | 60 min |
| 04 | [Making decisions](101-zero-to-hero/phase-1-foundations/04-making-decisions.md) | foundations | 40 min |
| 05 | [Loops](101-zero-to-hero/phase-2-building-blocks/05-loops.md) | building-blocks | 35 min |
| 06 | [Functions](101-zero-to-hero/phase-2-building-blocks/06-functions.md) | building-blocks | 40 min |
| 07 | [Slices and maps](101-zero-to-hero/phase-2-building-blocks/07-slices-and-maps.md) | building-blocks | 40 min |
| 08 | [Files](101-zero-to-hero/phase-2-building-blocks/08-files.md) | building-blocks | 45 min |
| 09 | [Errors](101-zero-to-hero/phase-3-real-programs/09-errors.md) | real-programs | 40 min |
| 10 | [Structs and methods](101-zero-to-hero/phase-3-real-programs/10-structs-and-methods.md) | real-programs | 50 min |
| 11 | [Interfaces and packages](101-zero-to-hero/phase-3-real-programs/11-interfaces-and-packages.md) | real-programs | 45 min |
| 12 | [Project: expense tracker](101-zero-to-hero/phase-3-real-programs/12-expense-tracker.md) | real-programs | 90 min |

### 201 Hero to Super Hero (10 lessons, about 9 h)

You write `net/http` servers, JSON APIs, Postgres access with pgx, JWT middleware and a notes API in a container. Level overview: [201-hero-to-super-hero/README.md](201-hero-to-super-hero/README.md).

| Phase | Lesson | Time |
|---|---|---|
| 1 | [01. Interfaces, embedding and small interfaces](201-hero-to-super-hero/phase-1-core-skills/01-interfaces-and-embedding.md) | 40 min |
| 1 | [02. Goroutines and channels](201-hero-to-super-hero/phase-1-core-skills/02-goroutines-and-channels.md) | 45 min |
| 1 | [03. sync, context and cancellation](201-hero-to-super-hero/phase-1-core-skills/03-sync-context-cancellation.md) | 45 min |
| 1 | [04. Generics](201-hero-to-super-hero/phase-1-core-skills/04-generics.md) | 40 min |
| 2 | [05. net/http server: ServeMux patterns, handlers and middleware](201-hero-to-super-hero/phase-2-http-and-json/05-net-http-server.md) | 50 min |
| 2 | [06. JSON DTOs, validation and problem+json errors](201-hero-to-super-hero/phase-2-http-and-json/06-json-dtos-and-problems.md) | 50 min |
| 2 | [07. Configuration, slog logging and graceful shutdown](201-hero-to-super-hero/phase-2-http-and-json/07-config-slog-shutdown.md) | 50 min |
| 3 | [08. Postgres with pgx: pool, queries, transactions and a stored function](201-hero-to-super-hero/phase-3-data-and-security/08-postgres-with-pgx.md) | 60 min |
| 3 | [09. Authentication middleware: JWT validation basics](201-hero-to-super-hero/phase-3-data-and-security/09-auth-middleware-jwt.md) | 55 min |
| 4 | [10. Testing, and a mini project: the notes API in a container](201-hero-to-super-hero/phase-4-quality-and-ship/10-testing-and-notes-api.md) | 90 min (two sittings) |

### 301 Super Hero to Legendary (9 lessons, about 13 h)

| Phase | Lesson | Time |
|---|---|---|
| 1 | [01. Concurrency patterns: worker pools, pipelines, fan-out and fan-in, errgroup](301-super-hero-to-legendary/phase-1-concurrency-and-performance/01-concurrency-patterns.md) | 70 min |
| 1 | [02. The memory model, data races and the race detector](301-super-hero-to-legendary/phase-1-concurrency-and-performance/02-memory-model-and-race-detector.md) | 60 min |
| 1 | [03. Profiling with pprof and benchmarks](301-super-hero-to-legendary/phase-1-concurrency-and-performance/03-profiling-and-benchmarks.md) | 75 min |
| 2 | [04. Clean architecture in Go](301-super-hero-to-legendary/phase-2-architecture-and-services/04-clean-architecture.md) | 80 min |
| 2 | [05. gRPC services: protobuf, unary and streaming calls, buf](301-super-hero-to-legendary/phase-2-architecture-and-services/05-grpc-services.md) | 90 min |
| 2 | [06. Resilience: timeouts, retries, circuit breakers, rate limiting, idempotency](301-super-hero-to-legendary/phase-2-architecture-and-services/06-resilience.md) | 90 min |
| 3 | [07. Observability: slog logs, Prometheus metrics and OpenTelemetry traces](301-super-hero-to-legendary/phase-3-production/07-observability.md) | 100 min |
| 3 | [08. Security and supply chain: govulncheck, secrets, TLS, service-to-service JWT](301-super-hero-to-legendary/phase-3-production/08-security-and-supply-chain.md) | 110 min |
| 3 | [09. Release engineering and the production checklist](301-super-hero-to-legendary/phase-3-production/09-release-engineering.md) | 120 min |

The capstone that uses these skills in a full service is [capstones/backend-go](../../capstones/backend-go/README.md). Times are first-timer estimates from the lesson front matter; 301 times include your own measurements.

## How every lesson works

The notes below were written for 101. Levels 201 and 301 keep the same shape, but their lessons say where they differ (for example the modules they download); use the matching level folder.

The source is optional: each lesson shows the code and starter, and later changes show the exact replacement region. Start with lesson 01 to install Go and VS Code; then follow the numbered lessons.

### Get the optional source

The built ZIPs are in the repository folder [`packs/`](../../packs/): `go-<level>-phase-<n>-<slug>.zip` per phase and `go-101-all.zip`, `go-201-all.zip`, `go-301-all.zip` per level. Or open https://github.com/Uee03/Code101 and choose **Code > Download ZIP**. Or, if you already use Git, run `git clone https://github.com/Uee03/Code101.git` in a folder where you keep projects. Git is not needed for this course.

Extract the downloaded repository ZIP: **Windows**, right-click > **Extract All** > **Extract**; **macOS**, double-click; **Linux**, right-click > **Extract Here**, or run `unzip Code101-main.zip` in Downloads (use the actual downloaded filename if different). Open the extracted `Code101-main/source/go/101-zero-to-hero` folder to find `phase-1-foundations`, `phase-2-building-blocks`, and `phase-3-real-programs`. A cloned repository has the same `source/go/101-zero-to-hero` path. Each lesson's Before you start gives its full source path.

If an instructor gives you built phase ZIPs instead, extract them the same way. A phase ZIP extracts to `go-101-phase-1-foundations` (or its phase 2/3 name). **The all-level ZIP adds one level:** `go-101/go-101-phase-1-foundations/01-hello-go/code`, for example. Repository ZIPs use the `source/go/101-zero-to-hero/phase-1-foundations/...` layout instead; both contain the same lesson folders.

To run supplied code, in VS Code choose **File > Open Folder**, select the particular lesson's **code** folder, and choose **Select Folder** (Windows) or **Open** (macOS/Linux). Select **Terminal > New Terminal**, confirm its location with `Get-Location` (PowerShell) or `pwd` (macOS/Linux), then run `go run .` there. Do not initialize a supplied module again. Open only one lesson's folder, not the parent holding all modules.

### Working folder

Type your own finished example in a fresh folder outside the source download. These are exactly lesson 01's folder steps. Later lessons repeat them with every occurrence of `lesson01` replaced by the folder name explicitly listed in that lesson.

From any folder, **Windows PowerShell**:

**File: terminal (not a saved file)**
```powershell
New-Item -ItemType Directory -Force -Path "$HOME/code101/go/lesson01" | Out-Null
Set-Location "$HOME/code101/go/lesson01"
```

**macOS/Linux**:

**File: terminal (not a saved file)**
```bash
mkdir -p "$HOME/code101/go/lesson01"
cd "$HOME/code101/go/lesson01"
```

These commands create and select the folder without printing a result. `$HOME` means your personal folder. `Set-Location` is PowerShell's `cd`; `New-Item` creates the directory, `-Force` accepts an existing one, `-Path` supplies its location and `| Out-Null` hides the creation summary. `mkdir -p` creates a folder and any missing parents on macOS/Linux. Stop if a command reports an error.

In VS Code choose **File > Open Folder**, select that single lesson folder, then **Terminal > New Terminal**. The Explorer is the file list on the left. Hover over the folder name for **New File** (page with a plus) or **New Folder** (folder with a plus). Create each file with its shown relative path. Save with **Ctrl+S** (Windows/Linux) or **Cmd+S** (macOS); a dot on a tab means unsaved. On Windows enable **File Explorer > View > Show > File name extensions** to avoid `main.go.txt`.

Check the folder with `Get-Location` (PowerShell) or `pwd` (macOS/Linux); the displayed path must end in your lesson folder. The prompt usually shows that folder before `>` or `$` (sometimes `%` on macOS). If you are elsewhere, use that lesson's recovery command. Do not put one module inside another. Trust only your own folders or source obtained from this repository at the VS Code workspace-trust prompt.

### Module file

Each typed example runs the shown `go mod init example.com/code101/lessonNN` command **once**, inside its own new folder. The `NN` is replaced by the exact number shown in the lesson; do not type NN literally. Its output confirms the module name. `go.mod` describes that module; a **module path** is the practice name on its first line, also used to locate local package imports in lesson 11. The generated `go` number reflects your Go installation; **leave it alone**. The supplied reference and starter use the same structure with minimum `go 1.22.0`, which also works on newer Go.

Only the module name changes between lessons. Do not rerun initialization or edit the go line when working from supplied files. There are no downloaded library dependencies.

### Exercise folders

The lesson shows the full starter files, so no download is necessary. To type them yourself, create its named `tryNN` folder next to `lessonNN`, open it alone in VS Code, and create the files at the relative paths shown. Create any subfolders first. Do not run `go mod init`: type the shown starter `go.mod` too.

If you have the source, **copy the `starter` folder and rename it `try01`** for lesson 01; substitute each later lesson's explicitly listed try name. In your file manager, select `exercise/starter`, copy it, go to `$HOME/code101/go`, paste it, then rename that copied folder. Do not create try01 and paste starter inside it. The try folder must directly contain `go.mod` and `main.go` and, where shown, the helper files or child package folder.

Open only the try folder in VS Code, select **Terminal > New Terminal**, make your changes, save and run `go run .` there. The lesson gives the exact output to aim for. Try before opening Solution. Solution blocks contain changed regions with surrounding lines to locate them; replace those regions, not the whole file, and leave all other files unchanged. Never combine starter and solution into one module: two main functions conflict.

The 101 lessons use only Go's standard library. The project saves on `quit`, not on Ctrl+C; keep copies of any saved data you value.

## Toolchain note

- 101: minimum Go 1.22.0 (author toolchain Go 1.27.4), standard library only.
- 201: minimum Go 1.22.0; lessons 08 and 09 pin `pgx/v5 v5.7.2` and `golang-jwt/jwt/v5 v5.3.1`; Docker images `postgres:17-alpine`, `golang:1.27.4-alpine3.24` and `gcr.io/distroless/static-debian13:nonroot`.
- 301: `go 1.26.0` in every `go.mod`; pinned modules include `golang.org/x/sync v0.25.0`, `grpc v1.85.0`, `prometheus/client_golang v1.25.0` and OpenTelemetry `v1.47.0`; tools `buf v1.75.0` and `govulncheck v1.10.0`.
- These are teaching versions read on 2026-11-23, not a claim that they are the newest. Install Docker with the [Docker 101 install lesson](../docker/101-zero-to-hero/phase-1-containers/01-what-is-a-container.md).

## Tracking files

| Level | Plan | State |
|---|---|---|
| 101 | [_BRIEF-101.md](_BRIEF-101.md) | [_STATE-101.md](_STATE-101.md) |
| 201 | [_BRIEF-201.md](_BRIEF-201.md) | [_STATE-201.md](_STATE-201.md) |
| 301 | [_BRIEF-301.md](_BRIEF-301.md) | [_STATE-301.md](_STATE-301.md) |

Terms are defined in the [glossary](GLOSSARY.md).

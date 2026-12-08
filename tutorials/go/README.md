# Go: Zero to Hero, Hero to Super Hero, Super Hero to Legendary

Three levels on one language: 101 teaches Go from zero, 201 builds a tested `net/http` API with Postgres and JWT in a container, 301 covers concurrency patterns, profiling, clean architecture, gRPC, observability and release engineering. Pick the level that fits you; the order is your choice. Every lesson shows all files, so you can type everything yourself; the source is optional.

<!-- requirements-link -->
**What to install:** every tool, SDK, package and Docker image this track needs is listed in [REQUIREMENTS.md](REQUIREMENTS.md).

## Install checklist (do this once)

| Level | Tool | Version | Why | Where the install steps are | Check command and expected result |
|---|---|---|---|---|---|
| 101, 201, 301 | Go | 101 and 201: 1.22.0 or newer; **301: 1.26.0 or newer** (every 301 `go.mod` says `go 1.26.0`); the author used 1.27.4 | compiles and runs every program | [101 lesson 01, Step 2](101-zero-to-hero/phase-1-foundations/01-hello-go.md) (Windows, macOS, Linux, with download links) | `go version` prints `go version go1.27.4 windows/amd64` (your release, OS and chip may differ) |
| 101, 201, 301 | VS Code and the **Go** extension (`golang.go`) | current stable | editor with code completion and error underlines | [101 lesson 01, Step 3](101-zero-to-hero/phase-1-foundations/01-hello-go.md) | **Extensions > Installed** lists Go by Go Team at Google |
| 201 (lessons 08 and 10), 301 (lessons 07 and 09) | Docker Desktop with Compose v2 | current stable | runs Postgres, the notes API image and Prometheus | [Docker 101, lesson 01](../docker/101-zero-to-hero/phase-1-containers/01-what-is-a-container.md) | `docker compose version` prints a line starting `Docker Compose version v2` |
| 301 (lessons 05, 08) | `buf` v1.75.0, `govulncheck` v1.10.0 | pinned | gRPC code generation, vulnerability scan | the lesson installs each with `go install` | the lesson gives the command and its output |

Docker images used (pulled by the lessons): 201 `postgres:17-alpine`, `golang:1.27.4-alpine3.24`, `gcr.io/distroless/static-debian13:nonroot`; 301 adds `prom/prometheus:v3.16.0`. Libraries (pgx, JWT, gRPC, OpenTelemetry and so on) are downloaded by the `go mod tidy` command the lesson tells you to run; you install none by hand. Do 101 lesson 01 first even if you start at 201 or 301: every later level assumes that install.

<!-- verify-status:start -->
> **Verification (generated from the verify record):** 101: 12 of 12 labs pass; 201: 10 of 10 labs pass; 301: 9 of 9 labs pass. Last run 2026-12-06, Windows 11. A lab counts as verified when its code ran in a clean folder and printed what the lesson shows. Live state: [VERIFY-STATUS](../../docs/VERIFY-STATUS.md).
<!-- verify-status:end -->

Recommended background (not a gate): 101 needs nothing; 201 helps if you finished 101 (functions, structs, interfaces, errors, packages); 301 helps if you finished 201 and want to follow the [backend-go capstone](../../capstones/backend-go/README.md) too.

## Levels and lessons

### 101 Zero to Hero (12 lessons, about 9 h 40 min)

For complete beginners from any field. Start at 01 and work in order. Standard library only.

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

The source is optional: each lesson shows the code and starter, and later changes show the exact replacement region. Install Go and VS Code in lesson 01 (see the install checklist above), then follow the numbered lessons.

### Get the optional source

The built source is in ONE ZIP, [`packs/go.zip`](../../packs/go.zip): unzip it once and open `go/<level-folder>/<phase-folder>/<lesson>/`. Or open https://github.com/Uee03/Code101 and choose **Code > Download ZIP**. Or, if you already use Git, run `git clone https://github.com/Uee03/Code101.git` in a folder where you keep projects. Git is not needed for this course.

Extract the downloaded repository ZIP: **Windows**, right-click > **Extract All** > **Extract**; **macOS**, double-click; **Linux**, right-click > **Extract Here**, or run `unzip Code101-main.zip` in Downloads (use the actual downloaded filename if different). Open the extracted `Code101-main/source/go/101-zero-to-hero` folder to find `phase-1-foundations`, `phase-2-building-blocks`, and `phase-3-real-programs`. A cloned repository has the same `source/go/101-zero-to-hero` path. Each lesson's Before you start gives its full source path.

If you use the project zip `packs/go.zip` instead, extract it the same way. It holds `go/101-zero-to-hero/phase-1-foundations/01-hello-go/code`, for example (phase 2 and 3 are next to phase 1). Repository ZIPs use the `source/go/101-zero-to-hero/phase-1-foundations/...` layout instead; both contain the same lesson folders.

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

Only the module name changes between lessons. Do not rerun initialization or edit the go line when working from supplied files. There are no downloaded library dependencies, and your projects live outside GOPATH (see lesson 01, Step 2).

### Exercise folders

The lesson shows the full starter files, so no download is necessary. To type them yourself, create its named `tryNN` folder next to `lessonNN`, open it alone in VS Code, and create the files at the relative paths shown. Create any subfolders first. Do not run `go mod init`: type the shown starter `go.mod` too.

If you have the source, **copy the `starter` folder and rename it `try01`** for lesson 01; substitute each later lesson's explicitly listed try name. In your file manager, select `exercise/starter`, copy it, go to `$HOME/code101/go`, paste it, then rename that copied folder. Do not create try01 and paste starter inside it. The try folder must directly contain `go.mod` and `main.go` and, where shown, the helper files or child package folder.

Open only the try folder in VS Code, select **Terminal > New Terminal**, make your changes, save and run `go run .` there. The lesson gives the exact output to aim for. Try before opening Solution. Solution blocks contain changed regions with surrounding lines to locate them; replace those regions, not the whole file, and leave all other files unchanged. Never combine starter and solution into one module: two main functions conflict.

The 101 lessons use only Go's standard library. The project saves on `quit`, not on Ctrl+C; keep copies of any saved data you value.

Terms are defined in the [glossary](GLOSSARY.md). The Docker image and library versions each level uses are in the install checklist above; they are teaching versions, not a claim that they are the newest.

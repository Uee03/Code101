# Go 201: Hero to Super Hero

For developers who finished [Go 101](../101-zero-to-hero/phase-1-foundations/01-hello-go.md) and have written a little Go for a year or two. The level takes you from "I can write a console program" to "I can build, test and ship a small HTTP service": interfaces, concurrency, generics, `net/http`, JSON, configuration and logging, Postgres, token authentication, testing and a container image. Minimum **Go 1.22.0** (the standard-library router and per-iteration loop variables need it).

> **Status:** the lessons were run end to end on Windows 11 with Go 1.27.4 (see [VERIFY-STATUS](../../../docs/VERIFY-STATUS.md)). If your tool prints something different from a lesson, trust your tool and report it.

| Lesson | Read | Phase | You build |
|---|---|---|---|
| 01 | [Interfaces, embedding and small interfaces](phase-1-core-skills/01-interfaces-and-embedding.md) | core skills | a `Sender` seam, a wrapper by embedding, a fake in a test |
| 02 | [Goroutines and channels](phase-1-core-skills/02-goroutines-and-channels.md) | core skills | a worker pool and a pipeline |
| 03 | [sync, context and cancellation](phase-1-core-skills/03-sync-context-cancellation.md) | core skills | a safe counter, a timeout, a stoppable ticker |
| 04 | [Generics](phase-1-core-skills/04-generics.md) | core skills | `Map`, `Filter`, `Stack[T]`, `Set[T]` |
| 05 | [net/http server](phase-2-http-and-json/05-net-http-server.md) | HTTP and JSON | routes, handlers, middleware, an `http.Server` with timeouts |
| 06 | [JSON DTOs, validation and problem+json](phase-2-http-and-json/06-json-dtos-and-problems.md) | HTTP and JSON | a safe `POST` with RFC 9457 errors |
| 07 | [Configuration, slog and graceful shutdown](phase-2-http-and-json/07-config-slog-shutdown.md) | HTTP and JSON | environment config, structured logs, clean exit |
| 08 | [Postgres with pgx](phase-3-data-and-security/08-postgres-with-pgx.md) | data and security | Postgres in Compose, a pool, a transaction, a stored function |
| 09 | [Authentication middleware (JWT basics)](phase-3-data-and-security/09-auth-middleware-jwt.md) | data and security | a token verifier and role middleware |
| 10 | [Testing, and the notes API in a container](phase-4-quality-and-ship/10-testing-and-notes-api.md) | quality and ship | table-driven tests, a mini project, a non-root image |

The full production version of lessons 05 to 10 (all 27 operations, Keycloak, idempotency, hardening) is the capstone [`capstones/backend-go`](../../../capstones/backend-go/README.md); these lessons do not repeat it.

## What to install

Install Go once (Go 101 lesson 01 has the steps for Windows, macOS and Linux); the other rows are needed only from the lesson named. Every lesson repeats its own check commands in "Before you start".

| Tool | Version | Needed from | Why | Install | Check, and expected output |
|---|---|---|---|---|---|
| Go | 1.22.0 or newer (the author used 1.27.4) | lesson 01 | compiles, tests and runs every program; 1.22 adds the `ServeMux` method and wildcard patterns and per-iteration loop variables | [Go 101 lesson 01, Step 2](../101-zero-to-hero/phase-1-foundations/01-hello-go.md#step-2-install-go-for-your-os); download page https://go.dev/dl/ | `go version` prints a line such as `go version go1.27.4 windows/amd64` |
| VS Code and the Go extension (`golang.go`) | current stable | lesson 01 | editor with completion and error underlines | [Go 101 lesson 01, Step 3](../101-zero-to-hero/phase-1-foundations/01-hello-go.md#step-3-install-vs-code-and-the-go-extension) | Extensions list shows Go by Go Team at Google |
| curl | any recent version | lesson 05 | calls the servers you build | included in Windows 10 and 11, macOS and most Linux distributions; otherwise https://curl.se/download.html | `curl.exe --version` (Windows PowerShell) or `curl --version` prints a line starting `curl ` |
| Docker Desktop (Windows, macOS) or Docker Engine with the Compose plugin (Linux) | Compose v2 or newer | lessons 08 and 10 | runs PostgreSQL (08) and builds the image (10) | [Docker 101 lesson 01](../../docker/101-zero-to-hero/phase-1-containers/01-what-is-a-container.md); download page https://docs.docker.com/get-started/get-docker/ | `docker compose version` prints a line starting `Docker Compose version v2` or higher; `docker info` prints a `Server:` section |
| `github.com/jackc/pgx/v5` | v5.7.2 | lesson 08 | Go driver and connection pool for Postgres | `go mod tidy` in lesson 08 downloads it | `go list -m github.com/jackc/pgx/v5` |
| `github.com/golang-jwt/jwt/v5` | v5.3.1 | lesson 09 | creates and verifies tokens | `go mod tidy` in lesson 09 downloads it | `go list -m github.com/golang-jwt/jwt/v5` |
| Docker images | `postgres:17-alpine` (08); `golang:1.27.4-alpine3.24` and `gcr.io/distroless/static-debian13:nonroot` (10) | lessons 08 and 10 | database; build and runtime stages | pulled automatically by `docker compose up` | `docker image ls` lists them afterwards |

No other tool is needed: no router package, no ORM, no assertion library, no `psql` on your machine. Lessons 01 to 07 and 09 do not use Docker, and lesson 09 does not use Postgres.

Ports used: `127.0.0.1:8080` (lessons 05, 06, 07, 09, 10; run one server at a time) and `127.0.0.1:5433` (lesson 08, Postgres). To find what holds a port: Windows PowerShell `Get-NetTCPConnection -LocalPort 8080`; macOS and Linux `lsof -i :8080`; no output means the port is free.

## How every 201 lesson works

Every lesson has the same shape: outcomes, a recap of earlier lessons, the idea and its diagram, numbered steps that show **every file in full**, a prediction step before the first run, "How it works", a "Why this, not that" table, a three-part exercise (guided, change, stretch), self-check questions, common mistakes and one sourced best practice. Phase 1 lessons print their results; phase 2 to 4 lessons start a server and call it with `curl`.

An editor is used in every lesson (VS Code with the Go extension, as in 101). In Windows PowerShell type **`curl.exe`**, because plain `curl` is an alias for another command.

### Get the optional source

Every file is shown in the lesson, so you can follow by typing. The finished code, the exercise starters and the solutions are in the course repository https://github.com/Uee03/Code101 under `source/go/201-hero-to-super-hero/` (on that page choose **Code, Download ZIP**, or run `git clone https://github.com/Uee03/Code101.git`). Each phase folder has a `PACK-README.md`.

### Working folder

Each lesson uses its own folder and module, outside the downloaded source. For lesson `NN` use the folder `$HOME/code101/go201/lessonNN` and the module name `example.com/code101/go201/lessonNN`. Each lesson's Step 1 gives the exact commands; for lesson 01 they are:

**Windows PowerShell:**
```powershell
New-Item -ItemType Directory -Force -Path "$HOME/code101/go201/lesson01" | Out-Null
Set-Location "$HOME/code101/go201/lesson01"
go mod init example.com/code101/go201/lesson01
```
**macOS and Linux:**
```bash
mkdir -p "$HOME/code101/go201/lesson01"
cd "$HOME/code101/go201/lesson01"
go mod init example.com/code101/go201/lesson01
```
Leave the `go` line that `go mod init` writes alone. If you use the supplied source, do not run `go mod init`: `go.mod` is already there (pinned to `go 1.22.0`). Every command in a lesson says which folder it runs in. Check with `Get-Location` (PowerShell) or `pwd`; if you are in the wrong folder, `cd` back into the lesson folder, and remember Go commands only work inside a module (`go: go.mod file not found...` means wrong folder).

### Creating and saving a file

Every lesson says "Create `name.go`". In VS Code: open the lesson folder (in the terminal, inside the folder, type `code .`; or **File > Open Folder** and choose it), click the **New File** icon in the Explorer panel, type the file name exactly as shown (a name such as `auth/token.go` creates the folder `auth` if it is missing), paste the code from the lesson, and press **Ctrl+S** (**Cmd+S** on macOS). Save with UTF-8 encoding and no extra spaces in the file name. Files named `.env.example`, `.gitignore` and `.dockerignore` start with a dot: type the dot too.

Lessons 08 and 09 use libraries that are not in the standard library. Their `go.mod` lists them with a pinned version, and **you run `go mod tidy` once**: it downloads the libraries and creates `go.sum` (a checksum file). The supplied source does not contain `go.sum`, because `go mod tidy` makes it.

### Exercise folders

Every lesson ends with an exercise in three parts: guided, change and stretch. Two shapes exist.

- **Separate program** (lessons 01 to 07 and 10): create a new folder `tryNN` beside `lessonNN` (the lesson gives the commands), put the starter files in it (type them from the lesson, or copy them from `exercise/starter` of the source), and open only that folder. The starter has its own `go.mod`, so do **not** run `go mod init`. Run the command the lesson gives (`go run .` or `go test ./...`). `go.mod` has to be a direct child of `tryNN`.
- **Added to your lesson folder** (lessons 08 and 09): copy your finished `lessonNN` folder to `tryNN` and add the starter files into it, keeping their relative folders (for example `auth/roles.go`). Those lessons give the commands in "Try it".

The solution is in a `<details>` block under each exercise; try first, then compare. Solutions show what changed; where a file is replaced, the whole file is shown.

### Tests

From lesson 01 on, code ships with tests. Run them with `go test ./...` in the lesson folder; the last line starts with `ok`. Lessons 02, 03 and 10 also use the race detector (`go test -race ./...`), which on some platforms needs a C compiler (typical refusal: `go: -race requires cgo; enable cgo by setting CGO_ENABLED=1`); if it is refused, skip it.

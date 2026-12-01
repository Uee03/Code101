# Go cheat sheet

> **Written for:** Go 1.22.0 minimum (set in every supplied `go.mod`; the author machine runs 1.27.4), standard library first. Level 201 pins: `github.com/jackc/pgx/v5 v5.7.2`, `github.com/golang-jwt/jwt/v5 v5.3.1`. Official docs: [go.dev/doc](https://go.dev/doc/), [Effective Go](https://go.dev/doc/effective_go), [Go standard library](https://pkg.go.dev/std), [Go modules](https://go.dev/ref/mod).

## Commands

| I want to | Command |
|-----------|---------|
| Check the version | `go version` |
| Start a module (once per folder) | `go mod init example.com/hello` |
| Run | `go run .` |
| Build a small, reproducible binary | `go build -trimpath -o app .` |
| Add/clean dependencies | `go mod tidy`, `go mod verify`, `go mod download` |
| Test (verbose, one test, race detector) | `go test ./...`, `go test -v -run TestName`, `go test -race ./...` |
| Static checks | `go vet ./...` |
| Benchmark / profile | `go test -bench .`, `go tool pprof <file>` |

## Syntax you use every day

```go
package main

import ("errors"; "fmt"; "os")

type Task struct{ ID int; Title string }

func (t *Task) Rename(s string) { t.Title = s }          // pointer receiver: changes the original

func find(ts []Task, id int) (Task, error) {             // multiple returns; error is the last
    for _, t := range ts {
        if t.ID == id { return t, nil }
    }
    return Task{}, ErrNotFound
}

var ErrNotFound = errors.New("task not found")

func load(path string) error {
    f, err := os.Open(path)
    if err != nil { return fmt.Errorf("load %s: %w", path, err) }   // %w wraps
    defer f.Close()                                                   // runs when load returns
    return nil
}
// caller: if errors.Is(err, ErrNotFound) { ... }
```

| Need | Use |
|------|-----|
| Slices / maps | `append`, `len`, `make([]T, 0, n)`, `m[k]`, `v, ok := m[k]` |
| Interface | small, defined at the consumer; satisfied implicitly |
| Generics | `func Max[T cmp.Ordered](a, b T) T`; `any`, `comparable` |
| Sort/search | `slices.SortFunc`, `slices.Contains` |

## Concurrency

```go
ctx, cancel := context.WithTimeout(context.Background(), 2*time.Second)
defer cancel()

var wg sync.WaitGroup
results := make(chan string)
for _, u := range urls {
    wg.Add(1)
    go func() { defer wg.Done(); results <- fetch(ctx, u) }()
}
go func() { wg.Wait(); close(results) }()      // the sender side closes
for r := range results { fmt.Println(r) }
```

Guard shared maps and counters with `sync.Mutex` (or `sync.RWMutex`, `atomic`). `select { case v := <-ch: ... case <-ctx.Done(): ... }` waits on several things. `errgroup` runs goroutines and returns the first error.

## HTTP, JSON, tests

```go
mux := http.NewServeMux()
mux.HandleFunc("GET /healthz", func(w http.ResponseWriter, r *http.Request) { w.WriteHeader(http.StatusOK) })
mux.HandleFunc("GET /v1/tasks/{id}", func(w http.ResponseWriter, r *http.Request) { id := r.PathValue("id"); _ = id })

dec := json.NewDecoder(http.MaxBytesReader(w, r.Body, 1<<20))
dec.DisallowUnknownFields()                    // reject typos in the request body

ctx, stop := signal.NotifyContext(context.Background(), os.Interrupt)   // graceful shutdown
defer stop()
```

Log with `slog.New(slog.NewJSONHandler(os.Stdout, nil))`. Test handlers with `httptest.NewRequest` and `httptest.NewRecorder`; use `t.Run` for table-driven cases. Database: pgx with `$1, $2` placeholders, never string concatenation; keep the connection string in an environment variable.

## Common mistakes

> - **`go: go.mod file not found`**: you are in the wrong folder; `go mod init` once, or `cd` to the module.
> - **`fatal error: all goroutines are asleep - deadlock!`**: every send needs a receiver, and every `range` over a channel needs someone to `close` it.
> - **`fatal error: concurrent map writes`**: guard the map with a mutex.
> - **`method Send has pointer receiver`**: store `&FakeSender{}`, not `FakeSender{}`, in the interface.
> - **`cannot infer T`**: give the type argument, for example `NewSet[string]()`.

**Learn it:** [Hello, Go](../../tutorials/go/101-zero-to-hero/phase-1-foundations/01-hello-go.md), [Errors](../../tutorials/go/101-zero-to-hero/phase-3-real-programs/09-errors.md), [Goroutines and channels](../../tutorials/go/201-hero-to-super-hero/phase-1-core-skills/02-goroutines-and-channels.md), [sync, context, cancellation](../../tutorials/go/201-hero-to-super-hero/phase-1-core-skills/03-sync-context-cancellation.md), [Generics](../../tutorials/go/201-hero-to-super-hero/phase-1-core-skills/04-generics.md), [net/http server](../../tutorials/go/201-hero-to-super-hero/phase-2-http-and-json/05-net-http-server.md), [Postgres with pgx](../../tutorials/go/201-hero-to-super-hero/phase-3-data-and-security/08-postgres-with-pgx.md), [Testing](../../tutorials/go/201-hero-to-super-hero/phase-4-quality-and-ship/10-testing-and-notes-api.md). Terms: [Go glossary](../../tutorials/go/GLOSSARY.md).

# C# and .NET cheat sheet

> **Written for:** .NET SDK 11.0.100 (`net11.0`, nullable and implicit usings on, `global.json` with `latestPatch` roll-forward). Level 201 packages: EF Core and Npgsql 11.0.0, JwtBearer 11.0.0, FluentValidation 12.2.0, Dapper 2.1.100, xunit.v3.mtp-v2 4.0.3, `dotnet-ef` 11.0.0. Official docs: [.NET docs](https://learn.microsoft.com/dotnet/), [C# language](https://learn.microsoft.com/dotnet/csharp/), [ASP.NET Core](https://learn.microsoft.com/aspnet/core/), [EF Core](https://learn.microsoft.com/ef/core/).

## CLI

| I want to | Command |
|-----------|---------|
| Check the SDK (not only the runtime) | `dotnet --version`, `dotnet --list-sdks` |
| New console / web project | `dotnet new console -o Hello` / `dotnet new web -o Api` |
| Run | `dotnet run` or `dotnet run --project src/Api` |
| Build / restore / test | `dotnet build`, `dotnet restore`, `dotnet test` |
| Publish | `dotnet publish src/Api -c Release` |
| Local tool manifest | `dotnet new tool-manifest`, `dotnet tool restore` |
| EF migrations | `dotnet ef migrations add Init`, `dotnet ef database update` |
| Format check | `dotnet format --verify-no-changes` |

## Language

```csharp
string? name = Console.ReadLine();                 // string? = may be null (nullable checking is on)
int len = name?.Length ?? 0;                       // ?. and ?? keep null out of the way
if (!int.TryParse(text, out var qty)) { ... }      // no exception on bad input

public record Money(decimal Amount, string Currency);        // value equality, immutable by default
public record TaskItem(Guid Id, string Title) { public required string Owner { get; init; } }

var open = tasks.Where(t => !t.Done).OrderBy(t => t.Due).Select(t => t.Title).ToList();   // LINQ
var first = tasks.FirstOrDefault(t => t.Done);     // null when nothing matches; First(...) would throw
```

```csharp
public async Task<Note?> FindAsync(int id, CancellationToken ct)
    => await db.Notes.AsNoTracking().FirstOrDefaultAsync(n => n.Id == id, ct);   // always await
```

## Minimal API and dependency injection

```csharp
var builder = WebApplication.CreateBuilder(args);
builder.Services.AddScoped<INoteService, NoteService>();     // per request
// AddSingleton = one for the app, AddTransient = new each time
builder.Services.AddProblemDetails();
var app = builder.Build();
app.MapGet("/notes/{id:int}", async (int id, INoteService s) =>
    await s.FindAsync(id) is { } n ? Results.Ok(n) : Results.NotFound());
app.MapPost("/notes", (NoteCreate dto, INoteService s) => Results.Created("/notes/1", dto))
   .RequireAuthorization();
app.Run();
```

| Need | Use |
|------|-----|
| Settings | `IOptions<T>` bound from configuration |
| Request/response shapes | `record` DTOs, never the EF entity |
| Errors | `ProblemDetails` / `TypedResults.ValidationProblem` |
| JWT | `AddAuthentication().AddJwtBearer(...)`, then `RequireAuthorization()` |
| Database | `AddDbContext<AppDb>(...)`, `AsNoTracking()` for reads, `SaveChangesAsync()` |
| Raw SQL | `FromSqlInterpolated` / `ExecuteSqlRaw` with parameters, never string concatenation |
| API tests | `WebApplicationFactory<Program>`; unit tests with xUnit v3 |

## Common mistakes

> - **`dotnet` is not recognized** after installing: close and reopen the terminal; install the SDK, not only the runtime.
> - **`CS8602` possible null dereference**: keep `?.` with a fallback; the build succeeds but the program can crash.
> - **`CS4014` call is not awaited**: add `await`, or store the task and await it later.
> - **`Sequence contains no matching element`**: use `FirstOrDefault` and handle `null`.
> - **`CS0165` unassigned local**: let `TryParse` assign it with `out`, then use it only on success.

**Learn it:** [Hello, C#](../../tutorials/csharp/101-zero-to-hero/phase-1-foundations/01-hello-csharp.md), [Null safety and records](../../tutorials/csharp/101-zero-to-hero/phase-3-real-programs/11-null-safety-and-records.md), [LINQ](../../tutorials/csharp/201-hero-to-super-hero/phase-1-core-skills/03-linq.md), [async/await and Task](../../tutorials/csharp/201-hero-to-super-hero/phase-1-core-skills/04-async-await-and-task.md), [First ASP.NET Core API](../../tutorials/csharp/201-hero-to-super-hero/phase-2-web-apis/05-first-aspnet-core-api.md), [DI and options](../../tutorials/csharp/201-hero-to-super-hero/phase-2-web-apis/07-dependency-injection-and-options.md), [EF Core and Postgres](../../tutorials/csharp/201-hero-to-super-hero/phase-3-data/08-ef-core-and-postgres.md), [JWT auth](../../tutorials/csharp/201-hero-to-super-hero/phase-4-security-and-quality/10-jwt-authentication-and-authorization.md). Terms: [C# glossary](../../tutorials/csharp/GLOSSARY.md).

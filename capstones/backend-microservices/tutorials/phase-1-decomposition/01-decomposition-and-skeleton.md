---
track: capstone
level: 301
phase: 1
phase_name: decomposition
lesson: 01
title: "Decomposition and the walking skeleton"
time: 90 min
prerequisites: [capstone-platform-04, capstone-backend-monolith-recommended, docker-201, csharp-201]
versions: { dotnet_sdk: "11.0.100", target_framework: "net11.0", yarp: "2.3.0", opentelemetry: "1.21.0", docker_compose: "Compose v2 file format (5.x CLI)" }
verified: not yet run
source: capstones/backend-microservices/source/phase-1-decomposition/01-decomposition-and-skeleton/
assets: []
---

# 01. Decomposition and the walking skeleton

> **Draft: written but not yet run.** The code and the expected output in this lesson were prepared by reading the code and the official documentation. They have not been executed yet. If something does not behave as described, trust your tool's real output and report it.

## What you will be able to do
By the end of this chapter you will be able to:
- Explain, with the data-ownership rule, why the Tasks and Teams domain is cut into `teams`, `tasks` and `notifications`, and name the cost of every cut.
- Run a walking skeleton: a gateway and one service in Docker Compose, with the gateway as the only published port.
- Predict what the gateway answers for a known route, an unknown route and a service that is down.
- Read the shared `Kit` project and say which code is cross-cutting and which belongs to a service.

## Recap
1. (Platform chapter 04) What must a backend print to claim the contract? <details><summary>Answer</summary><code>18 passed, 0 failed</code> from <code>python scripts/conformance.py</code>.</details>
2. (Monolith capstone) What is a module boundary and what enforces it there? <details><summary>Answer</summary>A public contract per module and architecture tests that fail the build; here processes and networks enforce it instead.</details>
3. (C# 301 lesson 09 or Design 301 lesson 17) Name one reason **not** to split a monolith. <details><summary>Answer</summary>One small team, unclear boundaries, no operations capacity, or the pain is code quality (fix with modules, not services).</details>

Recommended before you start (nothing is required): [C# 301 06 Resilience with Polly](../../../../tutorials/csharp/301-super-hero-to-legendary/phase-3-resilience-and-messaging/06-resilience-with-polly.md), [07 Background services, the outbox pattern and sagas](../../../../tutorials/csharp/301-super-hero-to-legendary/phase-3-resilience-and-messaging/07-background-services-outbox-and-sagas.md), [08 Observability with OpenTelemetry](../../../../tutorials/csharp/301-super-hero-to-legendary/phase-3-resilience-and-messaging/08-observability-with-opentelemetry.md), [09 Modular monolith to microservices](../../../../tutorials/csharp/301-super-hero-to-legendary/phase-4-production/09-modular-monolith-to-microservices.md); [Design 301 13 Events, outbox and saga](../../../../tutorials/design/301-super-hero-to-legendary/phase-4-scale/13-events-outbox-saga.md), [14 Failure modes and resilience](../../../../tutorials/design/301-super-hero-to-legendary/phase-5-resilience-and-operations/14-failure-modes-resilience.md), [17 Monolith, modular monolith and microservices](../../../../tutorials/design/301-super-hero-to-legendary/phase-6-evolution/17-monolith-to-microservices.md); [Docker 301 07 Observability for containers](../../../../tutorials/docker/301-super-hero-to-legendary/phase-3-operations/07-observability-for-containers.md); [Design 301 05 Domain events, outbox and saga](../../../../tutorials/design/301-super-hero-to-legendary/phase-1-application-patterns/05-domain-events-outbox-and-saga.md).

## Why it matters
A city can be one big building or many small shops on a street. The big building is simpler to heat and to walk through. The shops can open, close, expand and burn down independently, but now you need roads, signs, a post office and a plan for when a road is closed. Splitting a program works the same way: the price is paid on every call that used to be a method call.

This chapter does not build much. It builds the **smallest thing that has the final shape**: a client talks to a gateway, the gateway talks to a service, both run in Docker and both can be asked if they are healthy. Every later chapter replaces a stub with something real while the shape stays. That is a *walking skeleton*, and it is how you keep a distributed system testable from day one.

## What you will build
A solution with three projects (`Kit`, `Gateway`, `TeamsService`), one `Dockerfile` for all of them, a Compose file with two containers, and the byte copies of the platform contract and conformance script. `TeamsService` answers only `GET /v1/teams` (an empty page) and its health endpoints. The gateway routes **all** teams routes already, so later chapters never touch the route file.

```mermaid
flowchart LR
    CLIENT["curl or a client"] -->|"127.0.0.1:8000"| GW["gateway<br/>YARP"]
    GW -->|"teams-service:8080"| TEAMS["teams-service<br/>stub"]
    KIT["Kit (a class library)<br/>problem details, health, telemetry"] -.-> GW
    KIT -.-> TEAMS
```

Conformance so far: no check of the 18 can pass yet (they need Keycloak); `health` is answered by hand with `curl`. **0 of 18 checks run; `GET /health` answers correctly.**

## Before you start
- **Tools.** The install table (version, why, command per operating system, check, download) is in the [README, section 2](../../README.md#2-what-to-install). This chapter needs: Docker Desktop with Linux containers, running (`docker version` prints a `Client:` and a `Server:` section; `docker compose version` prints a line starting `Docker Compose version v`); Git (`git --version`); the .NET SDK 11.0.100 or a newer 11.0.x (`dotnet --version`), used only for the build check at the end of Step 8 and for the exercise. Python 3.10 or newer is first used in chapter 2.
- **Host port 8000 must be free.** If it is not, the README (section 4, table "Ports") shows how to find the program that uses it.
- **Folders.** You work in a new folder `microservices` that sits next to a clone of the course repository. Create both once (folder: your home directory). Windows (PowerShell): `cd $HOME ; mkdir code101 ; cd code101 ; git clone https://github.com/Uee03/Code101.git`. macOS and Linux: `cd ~ && mkdir -p code101 && cd code101 && git clone https://github.com/Uee03/Code101.git`. You see `Cloning into 'Code101'...` and `done.`. The clone `code101/Code101` holds the platform files that Step 7 copies; Step 1 creates `code101/microservices`. If you already ran the clone in README section 3, skip this command (`mkdir` would report that the folder exists).
- **Files.** Every file is shown in full, so type or paste them. The finished code of this chapter, the exercise starter and the solution are in the clone: `code101/Code101/capstones/backend-microservices/source/phase-1-decomposition/01-decomposition-and-skeleton/` (the same folder is in `packs/backend-microservices.zip` under `backend-microservices/phase-1-decomposition/01-decomposition-and-skeleton/`).
- **Time:** 90 minutes. Two sittings are fine: stop after Step 7.
- Read the [TDD](../../TDD.md) sections 4.1 and 4.2 first (about 10 minutes).

New terms (also in the [glossary](../../GLOSSARY.md)): **microservice** (a small program that owns its data and is deployed on its own), **API gateway** (the single public door in front of the services), **walking skeleton** (the thinnest end-to-end slice that already has the final shape), **data ownership** (exactly one service writes a given table), **readiness vs liveness** (can it do its job now, versus is the process alive), **correlation id** (one id that follows a request through every service).

## Step 0. Decide the boundaries (a worksheet, no code)
Rule: **a table has exactly one owner; code that needs another service's data asks for it or keeps a copy fed by events, it never joins.** Apply it to the platform schema:

| Candidate | Tables | Why it is a boundary | What it costs |
|-----------|--------|----------------------|---------------|
| `teams-service` | users, teams, team_members | Membership decides who may see what; changes rarely, read by everyone | Others need membership facts: a replica plus a guarded call (chapters 3 and 5) |
| `tasks-service` | projects, tasks, comments, audit of those | The busiest data; one team can scale it alone; the contract's ETags and cursors live here | Projects must know their team: `team_id` is a plain id with no foreign key |
| `notifications-service` | notifications | Derived data; can be slow, late or down without hurting the product | Eventual by design |
| Not a service: projects alone | projects | A project without tasks has no behaviour; every task call would cross the boundary | Rejected (ADR-01) |
| Not a service: audit | audit_log | Needs read-your-writes in the conformance script | Stays with the writer (ADR-15) |

Ask yourself what would break if the boundary were drawn one table over. That question is the skill; the code below only makes the answer visible.

## Steps
### Step 1. Create the folder and the build files
Folder: `code101` in your home directory (Before you start made it). Create the project folder and its three sub-folders, then stay in `microservices` for every step unless a step names another folder (to get back later: `cd $HOME\code101\microservices` on Windows, `cd ~/code101/microservices` on macOS and Linux).

```powershell
cd $HOME\code101
mkdir microservices
cd microservices
mkdir src, contract, scripts
```
On macOS and Linux: `cd ~/code101 && mkdir -p microservices/src microservices/contract microservices/scripts && cd microservices`. Check: `dir` (macOS and Linux: `ls`) lists `contract`, `scripts` and `src`. Every later `mkdir a, b, c` line of this lesson is PowerShell; on macOS and Linux write `mkdir -p a b c` (spaces, no commas).

**File: `global.json`** pins the SDK so everyone (and the Docker build) uses the same compiler. `latestFeature` accepts a newer 11.0 feature band but never another major or minor version.
```json
{
  "sdk": {
    "rollForward": "latestFeature",
    "version": "11.0.100"
  }
}
```

**File: `Directory.Build.props`** is read by MSBuild for every project below it. It sets what all projects share, so each project file stays short.
```xml
<Project>

  <PropertyGroup>
    <TargetFramework>net11.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
    <InvariantGlobalization>true</InvariantGlobalization>
  </PropertyGroup>

</Project>
```
`Nullable` makes the compiler track `null`; `ImplicitUsings` adds the common `using` lines; `InvariantGlobalization` removes culture data the Alpine image does not have.

**File: `Directory.Packages.props`** is *central package management*: **every package version in the whole system is written here, once**. Projects then say `<PackageReference Include="X" />` without a version. This is how four processes stay on one set of versions.
```xml
<Project>

  <PropertyGroup>
    <ManagePackageVersionsCentrally>true</ManagePackageVersionsCentrally>
  </PropertyGroup>

  <ItemGroup>
    <PackageVersion Include="Yarp.ReverseProxy" Version="2.3.0" />
    <PackageVersion Include="Microsoft.AspNetCore.Authentication.JwtBearer" Version="11.0.0" />
    <PackageVersion Include="Microsoft.EntityFrameworkCore" Version="11.0.0" />
    <PackageVersion Include="Npgsql.EntityFrameworkCore.PostgreSQL" Version="11.0.0" />
    <PackageVersion Include="Npgsql.OpenTelemetry" Version="11.0.0" />
    <PackageVersion Include="RabbitMQ.Client" Version="7.3.0" />
    <PackageVersion Include="Microsoft.Extensions.Http.Resilience" Version="11.0.0" />
    <PackageVersion Include="OpenTelemetry.Extensions.Hosting" Version="1.21.0" />
    <PackageVersion Include="OpenTelemetry.Exporter.OpenTelemetryProtocol" Version="1.21.0" />
    <PackageVersion Include="OpenTelemetry.Instrumentation.AspNetCore" Version="1.21.0" />
    <PackageVersion Include="OpenTelemetry.Instrumentation.Http" Version="1.21.0" />
    <PackageVersion Include="OpenTelemetry.Instrumentation.Runtime" Version="1.21.0" />
    <PackageVersion Include="Microsoft.NET.Test.Sdk" Version="18.12.0" />
    <PackageVersion Include="xunit" Version="2.9.3" />
    <PackageVersion Include="xunit.runner.visualstudio" Version="3.1.5" />
  </ItemGroup>

</Project>
```
Most of these are used only in later chapters; listing them now means the file is final. The versions were read on 2026-12-01 (see [VERSIONS.md](../../VERSIONS.md)).

**File: `Microservices.slnx`** is the solution (the XML solution format of .NET 10 and later). It only exists so an IDE can open all projects; the Docker build names projects directly.
```xml
<Solution>
  <Folder Name="/src/">
    <Project Path="src/Kit/Kit.csproj" />
    <Project Path="src/Gateway/Gateway.csproj" />
    <Project Path="src/TeamsService/TeamsService.csproj" />
  </Folder>
</Solution>
```

**File: `.gitignore`**
```text
bin/
obj/
.env
```
**File: `.gitattributes`** keeps shell scripts on Unix line endings when the folder is a Git repository and Git on Windows converts the rest (a script with `\r\n` fails inside Linux containers; chapter 2 meets one and shows how to set the line ending in your editor).
```text
* text=auto
*.sh text eol=lf
```
**File: `.dockerignore`** keeps everything the image does not need out of the build context (smaller, faster, and no `.env` baked into an image).
```text
**/bin/
**/obj/
.env
.git
.gitignore
.gitattributes
*.md
Dockerfile
docker-compose*.yml
contract/
contracts/
db/
keycloak/
observability/
scripts/
tests/
```

### Step 2. The shared `Kit` project
Folder: `microservices`. Create the folders and the project:
```powershell
mkdir src/Kit, src/Kit/Problems, src/Kit/Http, src/Kit/Observability
```
Why a shared project at all? Problem details, correlation ids, health and telemetry are the same in every process; four copies would drift. The price is that the four services are released together when `Kit` changes. `Kit` holds **cross-cutting code only, never domain code** (ADR-14).

**File: `src/Kit/Kit.csproj`**
```xml
<Project Sdk="Microsoft.NET.Sdk">

  <ItemGroup>
    <FrameworkReference Include="Microsoft.AspNetCore.App" />
  </ItemGroup>

  <ItemGroup>
    <Using Include="Microsoft.AspNetCore.Builder" />
    <Using Include="Microsoft.AspNetCore.Hosting" />
    <Using Include="Microsoft.AspNetCore.Http" />
    <Using Include="Microsoft.AspNetCore.Routing" />
    <Using Include="Microsoft.Extensions.Configuration" />
    <Using Include="Microsoft.Extensions.DependencyInjection" />
    <Using Include="Microsoft.Extensions.Hosting" />
    <Using Include="Microsoft.Extensions.Logging" />
  </ItemGroup>

  <ItemGroup>
    <PackageReference Include="Npgsql.OpenTelemetry" />
    <PackageReference Include="OpenTelemetry.Extensions.Hosting" />
    <PackageReference Include="OpenTelemetry.Exporter.OpenTelemetryProtocol" />
    <PackageReference Include="OpenTelemetry.Instrumentation.AspNetCore" />
    <PackageReference Include="OpenTelemetry.Instrumentation.Http" />
    <PackageReference Include="OpenTelemetry.Instrumentation.Runtime" />
  </ItemGroup>

</Project>
```
A plain class library (`Microsoft.NET.Sdk`) that references the ASP.NET Core shared framework (`FrameworkReference`) so it can use `HttpContext` and friends. The `Using` items are the web SDK's implicit `using` lines, repeated because this is not a web project.

**File: `src/Kit/Problems/ProblemException.cs`**: one exception type any code can throw to say "answer with this status".
```csharp
namespace Code101.Kit;

// Thrown from anywhere in a request; ProblemExceptionHandler turns it into an RFC 9457 response.
public sealed class ProblemException(int status, string detail, string? code = null, IReadOnlyList<FieldError>? errors = null)
    : Exception(detail)
{
    public int Status { get; } = status;
    public string? Code { get; } = code;
    public IReadOnlyList<FieldError>? Errors { get; } = errors;

    public static ProblemException BadRequest(string detail) => new(StatusCodes.Status400BadRequest, detail);
    public static ProblemException NotFound(string what) => new(StatusCodes.Status404NotFound, $"{what} was not found.");
    public static ProblemException Forbidden(string detail) => new(StatusCodes.Status403Forbidden, detail);
    public static ProblemException Conflict(string detail, string? code = null) => new(StatusCodes.Status409Conflict, detail, code);
    public static ProblemException Unprocessable(string detail) => new(StatusCodes.Status422UnprocessableEntity, detail);
    public static ProblemException PreconditionFailed(string detail) => new(StatusCodes.Status412PreconditionFailed, detail);
    public static ProblemException PreconditionRequired() =>
        new(StatusCodes.Status428PreconditionRequired, "The If-Match header is required for this request.");
    public static ProblemException Unavailable(string detail) => new(StatusCodes.Status503ServiceUnavailable, detail);
    public static ProblemException Invalid(IReadOnlyList<FieldError> errors) =>
        new(StatusCodes.Status422UnprocessableEntity, "One or more fields are invalid.", null, errors);
}
```

**File: `src/Kit/Problems/ProblemResponses.cs`**: the RFC 9457 body and the writer. `Describe` maps a status to the contract's `type` slug (`https://code101.example/problems/not-found`). `traceId` is the OpenTelemetry trace id, so the client can quote it to support.
```csharp
using System.Diagnostics;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Diagnostics;

namespace Code101.Kit;

public sealed record FieldError(string Pointer, string Detail);

// RFC 9457 problem details. Null members are left out of the JSON.
public sealed record ProblemBody(
    string Type,
    string Title,
    int Status,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Detail,
    string Instance,
    string TraceId,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Code,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] IReadOnlyList<FieldError>? Errors);

public static class ProblemResponses
{
    private const string TypeBase = "https://code101.example/problems/";
    private const string ContentType = "application/problem+json";
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private static (string Slug, string Title) Describe(int status) => status switch
    {
        400 => ("bad-request", "Bad request"),
        401 => ("unauthorized", "Unauthorized"),
        403 => ("forbidden", "Forbidden"),
        404 => ("not-found", "Not found"),
        405 => ("bad-request", "Method not allowed"),
        409 => ("conflict", "Conflict"),
        412 => ("precondition-failed", "Precondition failed"),
        413 => ("payload-too-large", "Payload too large"),
        415 => ("bad-request", "Unsupported media type"),
        422 => ("validation-error", "Validation failed"),
        428 => ("precondition-required", "Precondition required"),
        429 => ("rate-limited", "Too many requests"),
        503 => ("internal-error", "Service unavailable"),
        >= 500 => ("internal-error", "Internal server error"),
        _ => ("bad-request", "Request failed"),
    };

    public static ProblemBody Build(HttpContext context, int status, string? detail = null, string? code = null,
        IReadOnlyList<FieldError>? errors = null)
    {
        var (slug, title) = Describe(status);
        var traceId = Activity.Current?.TraceId.ToString() ?? context.TraceIdentifier;
        return new ProblemBody(TypeBase + slug, title, status, detail, context.Request.Path, traceId, code, errors);
    }

    public static Task WriteAsync(HttpContext context, int status, string? detail = null, string? code = null,
        IReadOnlyList<FieldError>? errors = null)
    {
        context.Response.StatusCode = status;
        return context.Response.WriteAsJsonAsync(Build(context, status, detail, code, errors), Json, ContentType,
            context.RequestAborted);
    }

    // Called for responses that have a status code but no body, for example an unknown route (404).
    public static Task WriteStatusCodeAsync(StatusCodeContext context)
    {
        var http = context.HttpContext;
        return WriteAsync(http, http.Response.StatusCode);
    }
}
```

**File: `src/Kit/Problems/ProblemExceptionHandler.cs`**: ASP.NET Core calls this for every unhandled exception. A service can add `IProblemMapper`s for exceptions only it knows (chapter 2 adds database errors). A 503 gets `Retry-After`.
```csharp
using Microsoft.AspNetCore.Diagnostics;

namespace Code101.Kit;

// A service registers mappers for the exceptions only it knows about (database errors, for example).
public interface IProblemMapper
{
    ProblemException? Map(Exception exception);
}

public sealed class ProblemExceptionHandler(IEnumerable<IProblemMapper> mappers, ILogger<ProblemExceptionHandler> logger)
    : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken cancellationToken)
    {
        var problem = exception as ProblemException ?? mappers.Select(m => m.Map(exception)).FirstOrDefault(p => p is not null);
        if (problem is not null)
        {
            if (problem.Status == StatusCodes.Status503ServiceUnavailable)
            {
                context.Response.Headers.RetryAfter = "5";
            }
            await ProblemResponses.WriteAsync(context, problem.Status, problem.Message, problem.Code, problem.Errors);
        }
        else if (exception is BadHttpRequestException bad)
        {
            await ProblemResponses.WriteAsync(context, bad.StatusCode,
                bad.StatusCode == StatusCodes.Status413PayloadTooLarge
                    ? "The request body is larger than the 1 MB limit."
                    : "The request could not be read.");
        }
        else
        {
            logger.LogError(exception, "Unhandled exception for {Method} {Path}", context.Request.Method, context.Request.Path);
            await ProblemResponses.WriteAsync(context, StatusCodes.Status500InternalServerError, "An unexpected error occurred.");
        }
        return true;
    }
}
```

**File: `src/Kit/Http/Correlation.cs`**: the correlation id. The middleware takes `X-Correlation-Id` from the caller or invents one, copies it to the request (so the gateway forwards it) and to the response, and puts it in every log line of the request. `CorrelationHandler` adds it to outgoing `HttpClient` calls, so one id follows a request across services.
```csharp
using System.Diagnostics;

namespace Code101.Kit;

// The correlation id ties together every log line, HTTP call and message that one client request causes.
public static class CorrelationContext
{
    public const string Header = "X-Correlation-Id";

    private static readonly AsyncLocal<string?> Holder = new();

    // AsyncLocal flows with the request's async calls, so any code on the request path can read it.
    public static string? Current
    {
        get => Holder.Value;
        set => Holder.Value = value;
    }
}

// Takes the id from the caller or makes one, puts it on the request and response and in the log scope.
public sealed class CorrelationMiddleware(RequestDelegate next, ILogger<CorrelationMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        var id = context.Request.Headers[CorrelationContext.Header].FirstOrDefault();
        if (string.IsNullOrWhiteSpace(id) || id.Length > 64)
        {
            id = Guid.NewGuid().ToString("N");
        }
        context.Request.Headers[CorrelationContext.Header] = id;
        // OnStarting runs when the response begins, after a proxy copied the upstream headers, so the header is set once.
        context.Response.OnStarting(() =>
        {
            context.Response.Headers[CorrelationContext.Header] = id;
            return Task.CompletedTask;
        });
        CorrelationContext.Current = id;
        Activity.Current?.SetTag("correlation.id", id);
        using (logger.BeginScope(new Dictionary<string, object> { ["correlationId"] = id }))
        {
            await next(context);
        }
    }
}

// Adds the id to every outgoing HttpClient request (registered for all clients in ServiceDefaults).
public sealed class CorrelationHandler : DelegatingHandler
{
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        if (CorrelationContext.Current is { } id && !request.Headers.Contains(CorrelationContext.Header))
        {
            request.Headers.TryAddWithoutValidation(CorrelationContext.Header, id);
        }
        return base.SendAsync(request, cancellationToken);
    }
}
```

**File: `src/Kit/Http/RequestLoggingMiddleware.cs`**: one JSON log line per request. It logs the path but never the query string, headers or body, so tokens and search terms stay out of the logs.
```csharp
using System.Diagnostics;
using System.Security.Claims;

namespace Code101.Kit;

// One log line per request: method, path, status, time, user id, trace id. Never the query string, headers or body,
// so tokens, search terms and personal data stay out of the logs.
public sealed class RequestLoggingMiddleware(RequestDelegate next, ILogger<RequestLoggingMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        var started = Stopwatch.GetTimestamp();
        try
        {
            await next(context);
        }
        finally
        {
            logger.LogInformation("{Method} {Path} {Status} {ElapsedMs}ms user={UserId} trace={TraceId}",
                context.Request.Method, context.Request.Path.Value, context.Response.StatusCode,
                (long)Stopwatch.GetElapsedTime(started).TotalMilliseconds,
                context.User.FindFirstValue("sub") ?? "-", Activity.Current?.TraceId.ToString() ?? context.TraceIdentifier);
        }
    }
}
```

**File: `src/Kit/Http/Health.cs`**: two endpoints every process offers. **Liveness** (`/health/live`) means "the process runs": Docker restarts the container when it fails. **Readiness** (`/health/ready`) means "it can do its job" (database reachable, consumer connected): the gateway and Compose wait for it. Later chapters register `IReadinessProbe`s; for now there are none, so it answers 200.
```csharp
namespace Code101.Kit;

// A readiness probe answers one question: can this service do its job right now? (database reachable, consumer connected, ...)
public interface IReadinessProbe
{
    string Name { get; }

    Task<bool> CheckAsync(CancellationToken ct);
}

public static class HealthEndpoints
{
    // /health/live: the process runs (Docker restarts it when this fails). /health/ready: its dependencies work (the gateway and Compose wait for it).
    public static IEndpointRouteBuilder MapKitHealth(this IEndpointRouteBuilder app)
    {
        app.MapGet("/health/live", () => Results.Json(new { status = "ok" })).AllowAnonymous();
        app.MapGet("/health/ready", async (IEnumerable<IReadinessProbe> probes, CancellationToken ct) =>
        {
            var checks = new Dictionary<string, string>();
            foreach (var probe in probes)
            {
                bool up;
                try
                {
                    up = await probe.CheckAsync(ct);
                }
                catch (Exception) when (!ct.IsCancellationRequested)
                {
                    up = false;
                }
                checks[probe.Name] = up ? "up" : "down";
            }
            var ready = checks.Values.All(value => value == "up");
            return Results.Json(new { status = ready ? "ok" : "degraded", checks },
                statusCode: ready ? StatusCodes.Status200OK : StatusCodes.Status503ServiceUnavailable);
        }).AllowAnonymous();
        return app;
    }
}
```

**File: `src/Kit/Observability/Telemetry.cs`**: OpenTelemetry is switched on from day one, but exports nothing until the environment variable `OTEL_EXPORTER_OTLP_ENDPOINT` exists (chapter 7). `AddSource("Code101.*")` and `AddMeter("Code101.*")` listen to everything our own code will emit, with a wildcard, so later chapters add no registration. The health endpoints are filtered out of traces, otherwise Compose's checks every 5 seconds would drown the real requests.
```csharp
using Npgsql;
using OpenTelemetry;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;

namespace Code101.Kit;

public static class Telemetry
{
    // Traces and metrics through OpenTelemetry (logs stay as JSON on standard output). Nothing leaves the process until OTEL_EXPORTER_OTLP_ENDPOINT is set
    // (chapter 7 sets it for the observability profile), so this is safe to switch on from the first chapter.
    public static WebApplicationBuilder AddKitTelemetry(this WebApplicationBuilder builder, string serviceName)
    {
        var otel = builder.Services.AddOpenTelemetry()
            .ConfigureResource(resource => resource.AddService(serviceName))
            .WithTracing(tracing => tracing
                .AddSource("Code101.*")
                .AddAspNetCoreInstrumentation(options =>
                    options.Filter = context => !context.Request.Path.StartsWithSegments("/health"))
                .AddHttpClientInstrumentation()
                .AddNpgsql())
            .WithMetrics(metrics => metrics
                .AddMeter("Code101.*")
                .AddMeter("Npgsql")
                .AddAspNetCoreInstrumentation()
                .AddHttpClientInstrumentation()
                .AddRuntimeInstrumentation());
        if (!string.IsNullOrWhiteSpace(builder.Configuration["OTEL_EXPORTER_OTLP_ENDPOINT"]))
        {
            otel.UseOtlpExporter();
        }
        return builder;
    }
}
```

**File: `src/Kit/ServiceDefaults.cs`**: the two calls every process makes. `AddKitDefaults` registers (in this order) JSON console logs with scopes, telemetry, Kestrel limits (1 MB body, 32 KB headers: OWASP API4), the exception handler and the correlation handler for all `HttpClient`s. `UseKitDefaults` builds the pipeline in the same order everywhere: correlation first, so even an error response carries the id.
```csharp
namespace Code101.Kit;

public static class ServiceDefaults
{
    // What every process of the system shares: JSON logs, telemetry, problem details, a body size limit, correlation ids on outgoing calls.
    public static WebApplicationBuilder AddKitDefaults(this WebApplicationBuilder builder, string serviceName)
    {
        builder.Logging.ClearProviders();
        builder.Logging.AddJsonConsole(options => options.IncludeScopes = true);
        builder.AddKitTelemetry(serviceName);

        // Limits that stop one client from using all the memory or connections (OWASP API4).
        builder.WebHost.ConfigureKestrel(kestrel =>
        {
            kestrel.AddServerHeader = false;
            kestrel.Limits.MaxRequestBodySize = 1_048_576;
            kestrel.Limits.MaxRequestHeadersTotalSize = 32 * 1024;
            kestrel.Limits.RequestHeadersTimeout = TimeSpan.FromSeconds(15);
        });

        builder.Services.AddExceptionHandler<ProblemExceptionHandler>();
        builder.Services.AddProblemDetails();
        builder.Services.AddTransient<CorrelationHandler>();
        builder.Services.ConfigureHttpClientDefaults(http => http.AddHttpMessageHandler<CorrelationHandler>());
        return builder;
    }

    // The same order in every process: correlation id first, so even the error response carries it.
    public static WebApplication UseKitDefaults(this WebApplication app)
    {
        app.UseMiddleware<CorrelationMiddleware>();
        app.UseMiddleware<RequestLoggingMiddleware>();
        app.UseExceptionHandler();
        app.UseStatusCodePages(ProblemResponses.WriteStatusCodeAsync);
        return app;
    }
}
```

### Step 3. The stub `teams-service`
Folder: `microservices`.
```powershell
mkdir src/TeamsService
```
**File: `src/TeamsService/TeamsService.csproj`**: a web project that references `Kit`.
```xml
<Project Sdk="Microsoft.NET.Sdk.Web">

  <ItemGroup>
    <ProjectReference Include="..\Kit\Kit.csproj" />
  </ItemGroup>

</Project>
```
**File: `src/TeamsService/Program.cs`**: four lines of setup, the health endpoints and one stub route. The stub already has the contract's page shape (`items`, `page.limit`, `page.nextCursor`), so a client written today keeps working when chapter 2 fills it.
```csharp
using Code101.Kit;

var builder = WebApplication.CreateBuilder(args);
builder.AddKitDefaults("teams-service");

var app = builder.Build();

app.UseKitDefaults();
app.MapKitHealth();

// A stub for the walking skeleton: the real list arrives in chapter 2. It already has the contract's page shape.
app.MapGet("/v1/teams", () => Results.Json(new
{
    items = Array.Empty<object>(),
    page = new { limit = 25, nextCursor = (string?)null },
}));

app.Run();
```
**File: `src/TeamsService/appsettings.json`**: `AllowedHosts` is `*` because the only callers are other containers that use the name `teams-service` as host (nothing outside Docker can reach the service).
```json
{
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft.AspNetCore": "Warning"
    }
  },
  "AllowedHosts": "*"
}
```

### Step 4. The gateway
Folder: `microservices`.
```powershell
mkdir src/Gateway, src/Gateway/Edge
```
**File: `src/Gateway/Gateway.csproj`**: YARP is the reverse proxy library. The `Content Update` line makes sure the route files are copied next to the program.
```xml
<Project Sdk="Microsoft.NET.Sdk.Web">

  <ItemGroup>
    <PackageReference Include="Yarp.ReverseProxy" />
  </ItemGroup>

  <ItemGroup>
    <ProjectReference Include="..\Kit\Kit.csproj" />
  </ItemGroup>

  <ItemGroup>
    <Content Update="routes.*.json" CopyToOutputDirectory="PreserveNewest" CopyToPublishDirectory="PreserveNewest" />
  </ItemGroup>

</Project>
```
**File: `src/Gateway/routes.teams.json`**: the routes and the cluster for `teams-service`, as **data**. Read it as a table. Each route has a path pattern (ASP.NET Core route syntax), the cluster it forwards to and the name of an authorization policy. `Order` decides ties: lower wins. The two `audit-*` routes show routing by **query string**: `GET /v1/audit-log?entityType=team` goes to teams (order 5); without an `entityType` the fallback route answers (order 90). Chapter 3 adds the same query match for tasks. The `Health` section lists what `GET /health` asks.
```json
{
  "ReverseProxy": {
    "Routes": {
      "teams-me": {
        "ClusterId": "teams",
        "AuthorizationPolicy": "authenticated",
        "Match": { "Path": "/v1/me" }
      },
      "teams-users": {
        "ClusterId": "teams",
        "AuthorizationPolicy": "authenticated",
        "Match": { "Path": "/v1/users" }
      },
      "teams-teams": {
        "ClusterId": "teams",
        "AuthorizationPolicy": "authenticated",
        "Order": 20,
        "Match": { "Path": "/v1/teams" }
      },
      "teams-teams-sub": {
        "ClusterId": "teams",
        "AuthorizationPolicy": "authenticated",
        "Order": 20,
        "Match": { "Path": "/v1/teams/{**rest}" }
      },
      "teams-sagas": {
        "ClusterId": "teams",
        "AuthorizationPolicy": "authenticated",
        "Match": { "Path": "/v1/admin/sagas/{**rest}" }
      },
      "audit-teams": {
        "ClusterId": "teams",
        "AuthorizationPolicy": "authenticated",
        "Order": 5,
        "Match": {
          "Path": "/v1/audit-log",
          "QueryParameters": [
            { "Name": "entityType", "Values": [ "team", "member" ], "Mode": "Exact" }
          ]
        }
      },
      "audit-default": {
        "ClusterId": "teams",
        "AuthorizationPolicy": "authenticated",
        "Order": 90,
        "Match": { "Path": "/v1/audit-log" }
      }
    },
    "Clusters": {
      "teams": {
        "Destinations": {
          "teams-service": { "Address": "http://teams-service:8080/" }
        },
        "HttpRequest": { "ActivityTimeout": "00:00:30" }
      }
    }
  },
  "Health": {
    "Services": {
      "teams": { "Url": "http://teams-service:8080/health/ready", "Critical": true }
    }
  }
}
```
Everything the gateway does **not** list is unreachable: there is no catch-all, and `/internal` and `/health/*` of the services have no route. That is your API inventory (OWASP API9).

**File: `src/Gateway/Edge/GatewayHealth.cs`**: the contract's `GET /health`. The gateway has no database, so it asks each service listed under `Health:Services` for `/health/ready` with a 2 second timeout. A **critical** service that is down gives 503 and `"database": "down"`; a non-critical one only makes the status `degraded`.
```csharp
namespace Code101.Gateway;

public sealed class HealthTarget
{
    public string Url { get; init; } = "";
    public bool Critical { get; init; } = true;
}

public sealed record HealthBody(string Status, string Version, string Database);

public static class GatewayHealth
{
    public static IServiceCollection AddGatewayHealth(this IServiceCollection services)
    {
        // Short timeout: a health answer that takes seconds is already an answer.
        services.AddHttpClient("health", client => client.Timeout = TimeSpan.FromSeconds(2));
        return services;
    }

    // GET /health is the contract's health operation. The gateway has no database, so it asks every service it routes to.
    // A critical service that is down gives 503 and "database": "down"; a non-critical one only gives "degraded".
    public static IEndpointRouteBuilder MapGatewayHealth(this IEndpointRouteBuilder app)
    {
        app.MapGet("/health", async (IHttpClientFactory clients, IConfiguration configuration, CancellationToken ct) =>
        {
            var targets = configuration.GetSection("Health:Services").Get<Dictionary<string, HealthTarget>>() ?? [];
            var client = clients.CreateClient("health");
            var results = await Task.WhenAll(targets.Select(async pair =>
                (pair.Value.Critical, Up: await ProbeAsync(client, pair.Value.Url, ct))));
            var criticalDown = results.Any(result => result.Critical && !result.Up);
            var anyDown = results.Any(result => !result.Up);
            return Results.Json(new HealthBody(anyDown ? "degraded" : "ok", "1.0.0", criticalDown ? "down" : "up"),
                statusCode: criticalDown ? StatusCodes.Status503ServiceUnavailable : StatusCodes.Status200OK);
        }).AllowAnonymous();
        return app;
    }

    private static async Task<bool> ProbeAsync(HttpClient client, string url, CancellationToken ct)
    {
        try
        {
            using var response = await client.GetAsync(url, ct);
            return response.IsSuccessStatusCode;
        }
        catch (Exception) when (!ct.IsCancellationRequested)
        {
            return false;
        }
    }
}
```
**File: `src/Gateway/Program.cs`**: read it top to bottom. The route file is added to the configuration; the defaults and health endpoints come from `Kit`; an authorization policy named `authenticated` exists but **lets everyone in** until chapter 4 (so the route file never changes); `LoadFromConfig` hands the `ReverseProxy` section to YARP; `MapReverseProxy` turns the routes into endpoints.
```csharp
using Code101.Gateway;
using Code101.Kit;

var builder = WebApplication.CreateBuilder(args);

// One routes file per service: a chapter that adds a service adds a file and one line here.
builder.Configuration.AddJsonFile("routes.teams.json", optional: false, reloadOnChange: false);

builder.AddKitDefaults("gateway");
builder.Services.AddGatewayHealth();
// The routes carry the policy name "authenticated". Until chapter 4 it lets everyone in, so the route files never have to change.
builder.Services.AddAuthorization(options => options.AddPolicy("authenticated", policy => policy.RequireAssertion(_ => true)));
builder.Services.AddReverseProxy().LoadFromConfig(builder.Configuration.GetSection("ReverseProxy"));

var app = builder.Build();

app.UseKitDefaults();
app.UseAuthorization();
app.MapKitHealth();
app.MapGatewayHealth();
app.MapReverseProxy();

app.Run();
```
**File: `src/Gateway/appsettings.json`**: `AllowedHosts` limits the `Host` headers the gateway answers to (OWASP API8).
```json
{
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft.AspNetCore": "Warning",
      "Yarp": "Warning"
    }
  },
  "AllowedHosts": "localhost;127.0.0.1"
}
```

### Step 5. One Dockerfile for every process
Folder: `microservices`.

**File: `Dockerfile`**: a **multi-stage** build. Stage 1 (`build`) uses the SDK image (compiler, about 1 GB) and publishes the chosen project; stage 2 (`runtime`) starts from the small ASP.NET image and copies only the published output. The build argument `SERVICE` selects the project, so the same file builds `Gateway` and `TeamsService`. Restore runs in its own layer, before the sources are copied, so editing code does not download packages again. The last lines drop root: the base image defines the user `app` and `APP_UID`.
```dockerfile
# syntax=docker/dockerfile:1

# One Dockerfile builds all four processes. The build argument SERVICE is the folder name under src/ (Gateway, TeamsService, ...).

# Stage 1: build with the SDK image (compiler and NuGet, about 1 GB). Only the published output moves on.
FROM mcr.microsoft.com/dotnet/sdk:11.0.100-alpine3.24 AS build
ARG SERVICE
WORKDIR /src

# Restore first, on its own layer: it re-runs only when a project file or a pinned version changes.
COPY global.json Directory.Build.props Directory.Packages.props ./
COPY src/Kit/Kit.csproj src/Kit/
COPY src/${SERVICE}/${SERVICE}.csproj src/${SERVICE}/
RUN dotnet restore src/${SERVICE}/${SERVICE}.csproj

COPY src/Kit/ src/Kit/
COPY src/${SERVICE}/ src/${SERVICE}/
RUN dotnet publish src/${SERVICE}/${SERVICE}.csproj -c Release --no-restore -o /app/publish /p:UseAppHost=false

# Stage 2: the small ASP.NET runtime image (no SDK, no compiler).
FROM mcr.microsoft.com/dotnet/aspnet:11.0.0-alpine3.24 AS runtime
ARG SERVICE
WORKDIR /app
COPY --from=build /app/publish ./

# Listen on all interfaces inside the container; Compose decides what the host can reach.
# Urls is the key appsettings.json uses too, and an environment variable beats the file.
ENV Urls=http://0.0.0.0:8080 \
    DOTNET_EnableDiagnostics=0 \
    APP_DLL=${SERVICE}.dll
EXPOSE 8080

# The base image defines the unprivileged user "app" and sets APP_UID; never run a service as root.
USER $APP_UID
# exec replaces the shell, so dotnet is process 1 and receives the stop signal from Docker.
ENTRYPOINT ["sh", "-c", "exec dotnet $APP_DLL"]
```
`ARG SERVICE` must be repeated in the second stage because every stage starts clean. `EXPOSE 8080` only documents the port; it publishes nothing.

### Step 6. Compose and the environment file
**File: `.env.example`**: fake, local values; Compose reads `.env` (which Git ignores), never this file.
```text
# Disposable local practice only. Never reuse these values for a real system.
GATEWAY_PORT=8000
TASKS_NETWORK=tasksteams-net
```
**File: `docker-compose.yml`**: read the anchor first. `x-service: &service` names a block of settings that both services copy with `<<: *service`: restart policy, a **read-only root file system** with a writable `/tmp` in memory, **no Linux capabilities**, `no-new-privileges`, and the shared network. Then the two services. `teams-service` has **no `ports:` key: it is unreachable from the host.** Only the gateway publishes a port, bound to `127.0.0.1` so other computers on your network cannot reach it. `depends_on` with `service_healthy` makes Compose start the gateway only after the service answers its health check, and the project `name:` is `code101-ms`.
```yaml
name: code101-ms

# Settings every service container shares (a YAML anchor): read-only file system, no capabilities, no new privileges.
x-service: &service
  restart: unless-stopped
  read_only: true
  tmpfs:
    - /tmp
  cap_drop:
    - ALL
  security_opt:
    - no-new-privileges:true
  networks:
    - tasksteams

services:
  teams-service:
    <<: *service
    build:
      context: .
      args:
        SERVICE: TeamsService
    image: code101/ms-teams-service:1.0
    healthcheck:
      test: ["CMD", "wget", "-q", "-O", "/dev/null", "http://127.0.0.1:8080/health/live"]
      interval: 5s
      timeout: 3s
      retries: 12
      start_period: 5s

  gateway:
    <<: *service
    build:
      context: .
      args:
        SERVICE: Gateway
    image: code101/ms-gateway:1.0
    environment:
      Urls: "http://0.0.0.0:8000"
    ports:
      - "127.0.0.1:${GATEWAY_PORT:-8000}:8000"
    depends_on:
      teams-service:
        condition: service_healthy
    healthcheck:
      test: ["CMD", "wget", "-q", "-O", "/dev/null", "http://127.0.0.1:8000/health/live"]
      interval: 5s
      timeout: 3s
      retries: 12
      start_period: 5s

networks:
  tasksteams:
    name: ${TASKS_NETWORK:-tasksteams-net}
```
The health check runs *inside* the container with `wget` (part of Alpine's BusyBox), so it needs no published port.

### Step 7. The platform files, copied byte for byte
The contract and the conformance script are **never edited** here. Copy them from the clone of the course repository, which is the sibling folder `Code101` of `microservices` (Before you start). Folder: `microservices`.
```powershell
Copy-Item ..\Code101\capstones\platform\source\phase-4-conformance\04-conformance-script\code\openapi.yaml contract\openapi.yaml
Copy-Item ..\Code101\capstones\platform\source\phase-4-conformance\04-conformance-script\code\scripts\conformance.py scripts\conformance.py
```
On macOS and Linux: `cp ../Code101/capstones/platform/source/phase-4-conformance/04-conformance-script/code/openapi.yaml contract/openapi.yaml` and `cp ../Code101/capstones/platform/source/phase-4-conformance/04-conformance-script/code/scripts/conformance.py scripts/conformance.py`. These two files are 47 KB and 14 KB; they are not repeated here (the platform chapters 01 and 04 show them). Check that each copy is identical to its original: on Windows run `Get-FileHash contract\openapi.yaml, ..\Code101\capstones\platform\source\phase-4-conformance\04-conformance-script\code\openapi.yaml -Algorithm SHA256` and `Get-FileHash scripts\conformance.py, ..\Code101\capstones\platform\source\phase-4-conformance\04-conformance-script\code\scripts\conformance.py -Algorithm SHA256`; on macOS and Linux run `shasum -a 256` with the same two paths of each pair (forward slashes). You see two lines with the **same** hash for each pair. If the hashes differ, copy again. This is the rule "the contract is the source of truth".

### Step 8. Predict, then run
Before you start anything, **predict**: what will `curl.exe -i http://127.0.0.1:8000/v1/nothing` print for the status line, the content type and the body? (Hint: the gateway has no route for it, and `UseStatusCodePages` writes the body.) Write your guess down.

Create `.env`, build and start (folder `microservices`). The first build downloads the SDK image and the NuGet packages and takes a few minutes.
```powershell
Copy-Item .env.example .env
docker compose -p code101-ms up -d --build --wait
```
On macOS and Linux: `cp .env.example .env`. Typical output (Compose prints one line per resource; wording and order differ between versions, and the build prints many more lines):
```text
 ✔ Image code101/ms-teams-service:1.0 Built
 ✔ Image code101/ms-gateway:1.0       Built
 ✔ Network tasksteams-net             Created
 ✔ Container code101-ms-teams-service-1 Healthy
 ✔ Container code101-ms-gateway-1       Healthy
```
`--wait` returns when both health checks pass. Now ask the questions (in **Windows PowerShell write `curl.exe`**, because `curl` is an alias of `Invoke-WebRequest`; on macOS and Linux write `curl`):
```powershell
curl.exe -s http://127.0.0.1:8000/health
curl.exe -s http://127.0.0.1:8000/v1/teams
curl.exe -s -i http://127.0.0.1:8000/v1/nothing -H "X-Correlation-Id: demo-123"
```
Expected output (the `traceId` is 32 random hexadecimal characters; other headers such as `Date` are omitted):
```text
{"status":"ok","version":"1.0.0","database":"up"}
{"items":[],"page":{"limit":25,"nextCursor":null}}
HTTP/1.1 404 Not Found
Content-Type: application/problem+json
X-Correlation-Id: demo-123

{"type":"https://code101.example/problems/not-found","title":"Not found","status":404,"instance":"/v1/nothing","traceId":"<32 hex characters>"}
```
Compare with your prediction. Then prove the service is private, and read the logs:
```powershell
docker compose -p code101-ms ps
docker compose -p code101-ms logs gateway --no-log-prefix --tail 5
```
`ps` lists a published port only for the gateway (`127.0.0.1:8000->8000/tcp`); `teams-service` shows none. The log lines are JSON objects; the request line contains `"GET /v1/nothing 404"` and the scope has `"correlationId":"demo-123"`.

Finally break something on purpose (folder `microservices`): `docker compose -p code101-ms stop teams-service`, then `curl.exe -s -i http://127.0.0.1:8000/v1/teams` and `curl.exe -s -i http://127.0.0.1:8000/health`. Expected: `HTTP/1.1 502 Bad Gateway` for the route (YARP answers 502 when the destination refuses the connection; the contract wants a 503 problem, which chapter 4 adds at the edge) and `HTTP/1.1 503 Service Unavailable` with `"database":"down"` for `/health`. Start it again with `docker compose -p code101-ms start teams-service`; `docker compose -p code101-ms ps` shows it `healthy` again after a few seconds.

**Clean up when you stop for the day.** Docker is temporary: `docker compose -p code101-ms down -v --remove-orphans` removes the containers, the network and the volumes (chapter 2 starts with `up` again, so nothing is lost). To also delete the images this chapter built: `docker image rm code101/ms-gateway:1.0 code101/ms-teams-service:1.0`.

**Expected output of the checks in detail (not yet run).** `docker compose -p code101-ms ps --format "{{.Service}} {{.Ports}}"` prints one line per container, and only the gateway has a published port:
```text
gateway 127.0.0.1:8000->8000/tcp
teams-service 
```
After you copy the solution of the exercise over the project, `dotnet build src/TeamsService/TeamsService.csproj --nologo` ends with `0 Error(s)`.

## How it works
1. **The request path.** The client calls `127.0.0.1:8000`. Kestrel hands the request to the gateway pipeline: correlation id, request log, exception handler, status pages, authorization, then YARP's endpoint, which matched the route by path and query. YARP forwards to `http://teams-service:8080/`; Docker's network resolves the name `teams-service` to the container. The service runs the same first four steps, then its endpoint.
2. **Why the gateway has routes as data.** Adding a service later means a new JSON file and one line in `Program.cs`; nothing is recompiled for a route change, and the file is your list of what the outside world may call.
3. **Why two health endpoints.** `live` decides whether Docker restarts the container; `ready` decides whether traffic should come. Mixing them is a classic outage: a database blip would make the orchestrator kill healthy processes.
4. **Why `Kit` exists and what it must never contain.** Cross-cutting code only. The day a `Team` class appears in `Kit`, you have a distributed monolith: services that cannot be released apart.
5. **Misconception to correct.** "Microservices means many repositories or many languages." No: it means independently *deployable* units that own their data. Here one repository and one language make the first chapters teachable; the boundaries are what count.

## Try it
The exercise is in three rungs. Starter: `exercise/starter/src/TeamsService/Program.cs`, which is your `src/TeamsService/Program.cs` from Step 3 plus two `TODO` comments, so edit your own file (folder `microservices`) and add your code where the comments are. Solution: `exercise/solution/src/TeamsService/Program.cs`; to compare, copy it over yours (Windows: `Copy-Item ..\Code101\capstones\backend-microservices\source\phase-1-decomposition\01-decomposition-and-skeleton\exercise\solution\src\TeamsService\Program.cs src\TeamsService\Program.cs`; macOS and Linux: the same with `cp` and forward slashes).
1. **Guided.** Make `GET /v1/users` answer the same empty page as `/v1/teams` (TODO 1 in the starter). The gateway already routes it. Check with `curl.exe -s http://127.0.0.1:8000/v1/users` after `docker compose -p code101-ms up -d --build --wait teams-service`.
2. **Change.** Make `GET /v1/me` answer a `501` problem details body whose `detail` is `Arrives in chapter 2.` by throwing a `ProblemException` (TODO 2). Predict the exact `title` and `type` before you look (see `Describe`).
3. **Stretch (design, no code).** The platform has `GET /v1/users`. It lives in `teams-service` here. Write down, in five lines, what changes if tasks-service needed the display name of an assignee on every task (an extra field in the contract is not allowed): which of the three options (call, replica, token claim) would you pick, and what would you measure to know you were wrong? No answer is given; chapter 3 shows the choice made for comments.

<details><summary>Solution for rungs 1 and 2</summary>

**File: `exercise/solution/src/TeamsService/Program.cs`**
```csharp
using Code101.Kit;

var builder = WebApplication.CreateBuilder(args);
builder.AddKitDefaults("teams-service");

var app = builder.Build();

app.UseKitDefaults();
app.MapKitHealth();

app.MapGet("/v1/teams", () => Results.Json(new
{
    items = Array.Empty<object>(),
    page = new { limit = 25, nextCursor = (string?)null },
}));

app.MapGet("/v1/users", () => Results.Json(new
{
    items = Array.Empty<object>(),
    page = new { limit = 25, nextCursor = (string?)null },
}));

app.MapGet("/v1/me", () =>
{
    throw new ProblemException(StatusCodes.Status501NotImplemented, "Arrives in chapter 2.");
});

app.Run();
```
The handler throws, `ProblemExceptionHandler` catches it, and `Describe(501)` falls into the `>= 500` arm: `type` ends in `/internal-error`, `title` is `Internal server error`, `status` 501.
</details>

## Check yourself
1. Which service owns the `tasks` table and what does tasks-service keep instead of a foreign key to teams? <details><summary>Answer</summary>tasks-service owns it; `projects.team_id` is a plain uuid, validated by code against a replica (chapters 3 and 5).</details>
2. **Predict:** you stop `teams-service` and call `GET /health`. Which status and body? <details><summary>Answer</summary>503 with <code>{"status":"degraded","version":"1.0.0","database":"down"}</code> because the only service is critical.</details>
3. Why does the Dockerfile copy the `.csproj` files and run `dotnet restore` before copying the sources? <details><summary>Answer</summary>Docker caches layers; the restore layer is rebuilt only when a project file or a version changes, not on every code edit.</details>
4. Name two reasons the container is safer than a default one. <details><summary>Answer</summary>Non-root user, read-only root file system, no capabilities, no new privileges, no published port for the service.</details>
5. What is the difference between `/health/live` and `/health/ready`? <details><summary>Answer</summary>Live: the process runs. Ready: its dependencies work, so it may receive traffic.</details>

## Common mistakes
| Symptom or error text | Cause | Fix |
|---|---|---|
| In PowerShell, `curl http://...` prints a security warning or `Invoke-WebRequest` objects | `curl` is an alias of `Invoke-WebRequest` | Write `curl.exe` |
| `Bind for 127.0.0.1:8000 failed: port is already allocated` (typical message) | Another process (a backend from another capstone) uses port 8000 | Stop it, or set `GATEWAY_PORT=8001` in `.env` and call that port |
| `NU1008: Projects that use central package version management should not define the version on the PackageReference items` (typical) | A `Version="..."` on a `PackageReference` | Remove it; the version lives in `Directory.Packages.props` |
| `NU1010: The PackageReference items ... do not define a corresponding PackageVersion` (typical) | A package is referenced but missing in `Directory.Packages.props` | Add a `PackageVersion` line |
| `The Compose file ... is invalid` or `yaml: line N: mapping values are not allowed` (typical) | A tab or wrong indentation in YAML | YAML allows spaces only; compare with the file above |
| `System.FormatException: Could not parse the JSON file` (typical) in the gateway log, container restarts | A comma or brace missing in `routes.teams.json` | Validate the JSON; the gateway stops at start |
| `curl` gives `Connection refused` right after `up` | You ran `up -d` without `--wait` and the gateway is still starting | Use `--wait`, or retry after a few seconds |
| `error during connect` ... `dockerDesktopLinuxEngine` or `Cannot connect to the Docker daemon` (typical) | Docker Desktop is not running | Start Docker Desktop, wait for "Engine running", check `docker version` |
| `Copy-Item : Cannot find path '...\Code101\capstones\platform\...'` (Step 7) | The repository clone is not the sibling folder `Code101` of `microservices` | Clone it as shown in Before you start, or use the full path of your clone in the command |
| `docker compose ... --build` fails with `COPY failed: file not found` | You ran it in the wrong folder | Run it where `docker-compose.yml` and `Dockerfile` are |
| `/v1/teams` works but a route you added returns 404 | Route file not loaded or not copied | Check `AddJsonFile` in `Program.cs` and the `Content Update` line in `Gateway.csproj` |

## Best practice
Make the first version of a distributed system a **walking skeleton**: all the kinds of parts (edge, service, container, health) connected and runnable before any of them is clever. Then every later change is a small step on something that already works. Source: Microservices.io, "Microservice chassis" and "API Gateway" patterns <https://microservices.io/patterns/microservices.html>; the YARP overview <https://learn.microsoft.com/aspnet/core/fundamentals/servers/yarp/yarp-overview>.

## Going further
- YARP route matching by header and query: <https://learn.microsoft.com/aspnet/core/fundamentals/servers/yarp/config-files>.
- The TDD section 4.5 lists the decisions and the honest "when not to use microservices". Read it again after chapter 3.
- The [monolith capstone](../../../backend-monolith/README.md) draws the same boundaries as modules; compare its folder list with Step 0.

## Summary
- You cut the domain by data ownership and named the cost of each cut.
- You built `Kit`, a stub `teams-service` and a YARP gateway that routes all teams routes from a JSON file.
- You ran them as two containers where only the gateway has a published port, on a read-only, non-root, capability-free image.
- You predicted and checked a 404 problem details body, a correlation id echo and a failing health check.

## Next lesson
[02. teams-service and its database](../phase-2-teams-service/02-teams-service.md): a real PostgreSQL database for the service, the team and member endpoints with ETag, idempotency and problem details, behind a stand-in identity.

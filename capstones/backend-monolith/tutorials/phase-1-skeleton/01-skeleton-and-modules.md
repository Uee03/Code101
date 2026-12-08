---
track: capstone
level: 301
phase: 1
phase_name: skeleton
lesson: 01
title: "Skeleton and module layout with architecture tests"
time: 90 min
prerequisites: [capstone-platform-04, capstone-backend-dotnet-01]
versions: { dotnet_sdk: "11.0.100", dotnet_runtime: "11.0.0", fastendpoints: "9.0.0", netarchtest_rules: "1.3.2", xunit: "2.9.3" }
verified: 2026-12-07 on Windows 11
source: capstones/backend-monolith/source/phase-1-skeleton/01-skeleton-and-modules/
assets: []
---

# 01. Skeleton and module layout with architecture tests


## What you will be able to do
By the end of this lesson you will be able to:
- **explain** what makes a monolith *modular* (boundaries that a tool enforces) and name the two kinds of project of a module (contracts and implementation);
- **write** a solution of ten projects whose only allowed arrows are "implementation to contracts";
- **write** architecture tests with NetArchTest and reflection that fail when a module reaches into another module;
- **predict** which test fails when you add a forbidden project reference, and **fix** it by moving the need into a contract.

## Recap
Three questions from earlier work. Try to answer before you open the answer.
1. In the platform capstone, what must a backend print to be allowed to claim the contract? <details><summary>Answer</summary>`python scripts/conformance.py` prints `18 passed, 0 failed`.</details>
2. In the single-project [backend-dotnet](../../../backend-dotnet/README.md) capstone, where does the rule "a user who is not in the team gets 404" live? <details><summary>Answer</summary>In `TeamAccess`, a class that every endpoint calls; it reads the `teams` and `team_members` tables directly.</details>
3. What does `Directory.Packages.props` do? <details><summary>Answer</summary>It switches on central package management: every `PackageVersion` is declared once, and project files use `PackageReference` without a `Version`.</details>

## Why it matters
Think of an office building with four departments. In a *layered* building (controllers, services, repositories) the rooms are grouped by job, and anyone may walk into any room. In a *modular* building each department has its own floor, a reception desk (its contract) and a locked door; you ask at the desk, you never open the filing cabinets. Many teams say "we have a modular monolith" and mean "we have folders". Folders do not stop anyone. This chapter builds the doors and the guard: separate projects, one small public project per module, and tests that fail the build when someone walks through a wall.

## What you will build
A solution with ten projects that compiles into one deployable process and does one visible thing: `GET /health` answers `{"status":"ok","version":"1.0.0"}`, and any unknown route answers an RFC 9457 problem document. The value is in the shape:

**Diagram 3: Module dependencies.** Open [diagrams/03-module-dependencies.drawio](../../diagrams/03-module-dependencies.drawio) (VS Code extension "Draw.io Integration", id `hediet.vscode-drawio`, or drag the file onto https://app.diagrams.net). This is the shape you build; the text carries the whole meaning.

How to read it:
- Ten projects. Blue boxes: the four module implementations `Teams`, `Tasks`, `Identity`, `Notifications`. Yellow: `Teams.Contracts`, `Tasks.Contracts`, `Identity.Contracts`. Green: `BuildingBlocks` (problems and helpers) and `SharedKernel` (event vocabulary). Grey: `Host`.
- A solid arrow is a project reference, the only way one project may use another. Implementations point to contracts (their own and other modules'), never to another implementation. Contracts point only to `SharedKernel`. `BuildingBlocks` points only to `SharedKernel`. `Host` points to every implementation and to `BuildingBlocks`.
- Dashed arrows are events (chapter 5): they are data on the wire, not references.

Plus one test project with seven architecture tests. Nothing here talks to a database yet; chapters 2 to 6 fill the modules.

## Before you start
- **Previous work:** none. This is the first chapter; nothing else has to be built before it.
- **Where you work:** a new empty folder named `monolith` (Step 1 creates it). Every command in this chapter runs inside it unless a step names another folder. Shell: PowerShell on Windows; macOS and Linux use Terminal and the same commands (only `curl.exe` becomes `curl`).
- **Tools** (how to install them: [README, section 1 "What to install"](../../README.md#1-what-to-install)). Check both in a terminal before you start:

  | Tool | Check | Expected output |
  |------|-------|-----------------|
  | .NET SDK 11.0.100 or newer 11.0.x | `dotnet --version` | a number that starts with `11.0` |
  | A text editor (for example Visual Studio Code) | open the `monolith` folder in it | the folder tree shows the files you create |

  This chapter needs no Docker and no Python. Chapters 2 to 6 need Docker (ports 5432, 8180 and 8000 free).
- **Time:** about 90 minutes: 20 minutes of reading and 70 of typing and running. Two sittings are fine; the break point is after Step 6.
- **Source pack (optional):** every file is shown in full in this lesson, so you can follow without it. The finished code, the exercise starter and the solution are in the course repository https://github.com/Uee03/Code101 under `capstones/backend-monolith/source/phase-1-skeleton/01-skeleton-and-modules/` (run `git clone https://github.com/Uee03/Code101.git`, or on the repository page choose **Code, Download ZIP**).
- **Recommended reading, not required:** [C# 301 clean architecture and vertical slices](../../../../tutorials/csharp/301-super-hero-to-legendary/phase-1-architecture/01-clean-architecture-and-vertical-slices.md) and [C# 301 modular monolith to microservices](../../../../tutorials/csharp/301-super-hero-to-legendary/phase-4-production/09-modular-monolith-to-microservices.md).

New terms (see the [glossary](../../GLOSSARY.md)): **module**, **contract assembly**, **published language**, **architecture test**, **central package management**, **composition root**.

## Steps
### Step 1. Create the folder and pin the SDK
Open a terminal in the folder where you keep your projects (for example `C:\code`, or `~/code` on macOS and Linux). Create the folder `monolith`, go into it, and create the files below inside it (each **File:** heading gives the path relative to `monolith`). If you get lost, run `cd` to the `monolith` folder again.

```powershell
mkdir monolith
cd monolith
```
Expected: no output on macOS and Linux; Windows PowerShell prints a small table headed `Directory:` for `mkdir`. The prompt now ends with `monolith`. Create the file `global.json` in `monolith` with this content:

**File: `global.json`**
```json
{
  "sdk": {
    "rollForward": "latestFeature",
    "version": "11.0.100"
  }
}
```
`global.json` tells the `dotnet` command which SDK to use in this folder. `latestFeature` allows a newer 11.0.x feature band, so the pin does not break on the next patch.

Create every folder this chapter needs now, so no later step has to say "create the folder". Run this in `monolith` (Windows PowerShell):
```powershell
New-Item -ItemType Directory -Force src/SharedKernel, src/BuildingBlocks/Problems, src/Identity.Contracts, src/Teams.Contracts, src/Tasks.Contracts, src/Identity, src/Teams, src/Tasks, src/Notifications, src/Host/Endpoints, src/Host/Problems, tests/ArchitectureTests | Out-Null
```
macOS and Linux:
```bash
mkdir -p src/SharedKernel src/BuildingBlocks/Problems src/Identity.Contracts src/Teams.Contracts src/Tasks.Contracts src/Identity src/Teams src/Tasks src/Notifications src/Host/Endpoints src/Host/Problems tests/ArchitectureTests
```
Expected: no output. Check with `Get-ChildItem src` (macOS and Linux: `ls src`): it lists `BuildingBlocks`, `Host`, `Identity`, `Identity.Contracts`, `Notifications`, `SharedKernel`, `Tasks`, `Tasks.Contracts`, `Teams` and `Teams.Contracts`.

### Step 2. Settings every project shares
**File: `Directory.Build.props`**
```xml
<Project>

  <PropertyGroup>
    <TargetFramework>net11.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
    <InvariantGlobalization>true</InvariantGlobalization>
  </PropertyGroup>

  <!-- Libraries that use ASP.NET Core set UsesAspNetCore=true. The web SDK adds these usings by itself; plain libraries do not. -->
  <ItemGroup Condition="'$(UsesAspNetCore)' == 'true'">
    <Using Include="Microsoft.AspNetCore.Http" />
    <Using Include="Microsoft.Extensions.Configuration" />
    <Using Include="Microsoft.Extensions.DependencyInjection" />
    <Using Include="Microsoft.Extensions.Hosting" />
    <Using Include="Microsoft.Extensions.Logging" />
  </ItemGroup>

</Project>
```
MSBuild reads a file named `Directory.Build.props` in a folder and applies it to every project below that folder. Line by line: `net11.0` is the target; `Nullable` makes the compiler warn about missing null checks; `ImplicitUsings` adds the common `using` lines for you; `InvariantGlobalization` removes culture data we do not need (smaller image later). The `ItemGroup` adds five extra global usings, but only for projects that set `UsesAspNetCore` to `true`: a contracts project must stay free of ASP.NET Core, so it does not set it.

**File: `Directory.Packages.props`**
```xml
<Project>

  <PropertyGroup>
    <ManagePackageVersionsCentrally>true</ManagePackageVersionsCentrally>
  </PropertyGroup>

  <ItemGroup>
    <PackageVersion Include="FastEndpoints" Version="9.0.0" />
    <PackageVersion Include="Microsoft.AspNetCore.Authentication.JwtBearer" Version="11.0.0" />
    <PackageVersion Include="Microsoft.EntityFrameworkCore" Version="11.0.0" />
    <PackageVersion Include="Npgsql" Version="11.0.0" />
    <PackageVersion Include="Npgsql.EntityFrameworkCore.PostgreSQL" Version="11.0.0" />
    <PackageVersion Include="Npgsql.OpenTelemetry" Version="11.0.0" />
    <PackageVersion Include="OpenTelemetry.Extensions.Hosting" Version="1.21.0" />
    <PackageVersion Include="OpenTelemetry.Instrumentation.AspNetCore" Version="1.21.0" />
    <PackageVersion Include="OpenTelemetry.Instrumentation.Http" Version="1.21.0" />
    <PackageVersion Include="OpenTelemetry.Exporter.Console" Version="1.21.0" />
    <PackageVersion Include="OpenTelemetry.Exporter.OpenTelemetryProtocol" Version="1.21.0" />
    <PackageVersion Include="Microsoft.NET.Test.Sdk" Version="18.12.0" />
    <PackageVersion Include="xunit" Version="2.9.3" />
    <PackageVersion Include="xunit.runner.visualstudio" Version="3.1.5" />
    <PackageVersion Include="NetArchTest.Rules" Version="1.3.2" />
  </ItemGroup>

</Project>
```
With ten projects, one list of versions beats ten lists. The OpenTelemetry packages are declared now and used in chapter 6. The versions come from [VERSIONS.md](../../VERSIONS.md). A project that names a package without a `PackageVersion` here fails at restore.

**File: `TasksTeams.slnx`**
```xml
<Solution>
  <Folder Name="/src/">
    <Project Path="src/SharedKernel/TasksTeams.SharedKernel.csproj" />
    <Project Path="src/BuildingBlocks/TasksTeams.BuildingBlocks.csproj" />
    <Project Path="src/Identity.Contracts/TasksTeams.Identity.Contracts.csproj" />
    <Project Path="src/Identity/TasksTeams.Identity.csproj" />
    <Project Path="src/Teams.Contracts/TasksTeams.Teams.Contracts.csproj" />
    <Project Path="src/Teams/TasksTeams.Teams.csproj" />
    <Project Path="src/Tasks.Contracts/TasksTeams.Tasks.Contracts.csproj" />
    <Project Path="src/Tasks/TasksTeams.Tasks.csproj" />
    <Project Path="src/Notifications/TasksTeams.Notifications.csproj" />
    <Project Path="src/Host/TasksTeams.Host.csproj" />
  </Folder>
  <Folder Name="/tests/">
    <Project Path="tests/ArchitectureTests/TasksTeams.ArchitectureTests.csproj" />
  </Folder>
</Solution>
```
The `.slnx` file is the new XML solution format. It only lists the projects.

**File: `.gitignore`**
```text
bin/
obj/
.env
**/bin/
**/obj/
```
Build output and the local `.env` never go into Git.

### Step 3. The shared kernel: the event vocabulary and nothing else
The folder `src/SharedKernel` (created in Step 1) holds a project with no dependencies:

**File: `src/SharedKernel/TasksTeams.SharedKernel.csproj`**
```xml
<Project Sdk="Microsoft.NET.Sdk">

</Project>
```

**File: `src/SharedKernel/IntegrationEvents.cs`**
```csharp
namespace TasksTeams.SharedKernel;

// Marker for a message that leaves a module. Events are plain records with ids and facts, never entities.
public interface IIntegrationEvent
{
}

// The stable name of an event on the wire and in the outbox table, for example "tasks.task-assigned.v1".
// The name, not the C# type name, is the contract: a type may be renamed, a name may not.
[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public sealed class IntegrationEventAttribute(string name) : Attribute
{
    public string Name { get; } = name;
}
```
An *integration event* is a message a module sends to the rest of the system. The interface is only a marker so code can say "this is an event". The attribute gives each event a **name that never changes**, even if the C# class is renamed: that name will be stored in a database column in chapter 5, so renaming it would orphan old rows.

**File: `src/SharedKernel/EntityChanged.cs`**
```csharp
using System.Text.Json;

namespace TasksTeams.SharedKernel;

public static class AuditActions
{
    public const string Create = "create";
    public const string Update = "update";
    public const string Delete = "delete";
}

// The one generic audit event (ADR-12). Every module that changes data publishes it; the Notifications module stores it.
[IntegrationEvent("audit.entity-changed.v1")]
public sealed record EntityChanged(string EntityType, Guid EntityId, string Action, Guid? ActorId, JsonElement Details)
    : IIntegrationEvent
{
    public static EntityChanged Create(string entityType, Guid entityId, string action, Guid? actorId, object? details = null) =>
        new(entityType, entityId, action, actorId, JsonSerializer.SerializeToElement(details ?? new { }, JsonSerializerOptions.Web));
}
```
`EntityChanged` is a **published language**: a vocabulary every module may speak because it lives in the one project nobody owns. It says "something of this type changed, by this actor, with these details". The `Create` helper turns any object into a JSON element so a publisher can write `new { name = "x" }`. The ADR table in the [TDD](../../TDD.md) explains why audit is an event (ADR-07 and ADR-12).

### Step 4. BuildingBlocks: technical helpers with no domain knowledge
The folder `src/BuildingBlocks/Problems` (created in Step 1) belongs to a project that holds code every module needs but that knows nothing about teams or tasks. In this chapter it holds the RFC 9457 problem details; later chapters add paging, ETags, the outbox and the migrator.

**File: `src/BuildingBlocks/TasksTeams.BuildingBlocks.csproj`**
```xml
<Project Sdk="Microsoft.NET.Sdk">

  <PropertyGroup>
    <UsesAspNetCore>true</UsesAspNetCore>
  </PropertyGroup>

  <ItemGroup>
    <FrameworkReference Include="Microsoft.AspNetCore.App" />
    <PackageReference Include="Microsoft.EntityFrameworkCore" />
    <PackageReference Include="Npgsql" />
    <PackageReference Include="Npgsql.EntityFrameworkCore.PostgreSQL" />
  </ItemGroup>

  <ItemGroup>
    <ProjectReference Include="..\SharedKernel\TasksTeams.SharedKernel.csproj" />
  </ItemGroup>

</Project>
```
A `FrameworkReference` to `Microsoft.AspNetCore.App` lets a plain class library use `HttpContext` and the other ASP.NET Core types without being a web project. `UsesAspNetCore` switches on the extra usings from Step 2.

**File: `src/BuildingBlocks/Problems/ProblemException.cs`**
```csharp
namespace TasksTeams.BuildingBlocks.Problems;

// Thrown from anywhere in the request pipeline; ProblemExceptionHandler turns it into an RFC 9457 response.
public sealed class ProblemException(int status, string detail, string? code = null) : Exception(detail)
{
    public int Status { get; } = status;
    public string? Code { get; } = code;

    public static ProblemException BadRequest(string detail) => new(StatusCodes.Status400BadRequest, detail);
    public static ProblemException NotFound(string what) => new(StatusCodes.Status404NotFound, $"{what} was not found.");
    public static ProblemException Forbidden(string detail) => new(StatusCodes.Status403Forbidden, detail);
    public static ProblemException Conflict(string detail, string? code = null) => new(StatusCodes.Status409Conflict, detail, code);
    public static ProblemException Unprocessable(string detail) => new(StatusCodes.Status422UnprocessableEntity, detail);
    public static ProblemException PreconditionFailed(string detail) => new(StatusCodes.Status412PreconditionFailed, detail);
    public static ProblemException PreconditionRequired() =>
        new(StatusCodes.Status428PreconditionRequired, "The If-Match header is required for this request.");
}
```
A business rule says `throw ProblemException.NotFound("Team")` instead of building an HTTP response; one handler (below) turns every such exception into the right JSON. That keeps module code free of response plumbing.

**File: `src/BuildingBlocks/Problems/ProblemResponses.cs`**
```csharp
using System.Diagnostics;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Diagnostics;

namespace TasksTeams.BuildingBlocks.Problems;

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
        409 => ("conflict", "Conflict"),
        412 => ("precondition-failed", "Precondition failed"),
        405 => ("bad-request", "Method not allowed"),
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
This is the same problem-details writer as the single-project backend, with one addition: 503 (used by the readiness check in chapter 6). `Describe` maps a status code to the `type` slug and the title that the platform contract lists. `Build` adds the request path as `instance` and the trace id, so a user can quote one id to support.

**File: `src/BuildingBlocks/Problems/DbErrors.cs`**
```csharp
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace TasksTeams.BuildingBlocks.Problems;

// Turns a database error into the problem the contract promises. There are no stored functions in this capstone,
// so there are no custom SQLSTATE codes: only the standard ones and the concurrency check of EF Core.
public static class DbErrors
{
    public static ProblemException? Map(Exception exception)
    {
        if (exception is DbUpdateConcurrencyException)
        {
            return ProblemException.PreconditionFailed("The resource changed since you read it. Fetch it again and retry.");
        }
        for (var inner = exception; inner is not null; inner = inner.InnerException)
        {
            if (inner is PostgresException pg)
            {
                return pg.SqlState switch
                {
                    PostgresErrorCodes.UniqueViolation => ProblemException.Conflict("A resource with the same name or key already exists."),
                    PostgresErrorCodes.ForeignKeyViolation => ProblemException.Unprocessable("A referenced resource does not exist."),
                    PostgresErrorCodes.CheckViolation => ProblemException.Unprocessable("A value breaks a rule of the database."),
                    _ => null,
                };
            }
        }
        return null;
    }
}
```
A database error such as "duplicate key" is a fact about the data, not a crash: `DbErrors.Map` turns the three standard SQLSTATE classes and EF Core's concurrency failure into 409, 422 and 412. Anything it does not know returns `null` and becomes a neutral 500.

**File: `src/BuildingBlocks/Problems/ProblemExceptionHandler.cs`**
```csharp
using Microsoft.AspNetCore.Diagnostics;

namespace TasksTeams.BuildingBlocks.Problems;

public sealed class ProblemExceptionHandler(ILogger<ProblemExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken cancellationToken)
    {
        var problem = exception as ProblemException ?? DbErrors.Map(exception);
        if (problem is not null)
        {
            await ProblemResponses.WriteAsync(context, problem.Status, problem.Message, problem.Code);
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
ASP.NET Core calls an `IExceptionHandler` for every unhandled exception. This one answers in three ways: a known problem (ours or a mapped database error), a malformed or too-large request, or an unknown failure. For the unknown case it logs the exception **with its stack trace on the server** and tells the client only "An unexpected error occurred." (OWASP API8: no internals in answers).

### Step 5. Contracts: the doors, written before the rooms
Each module's public face is a tiny project. We write all three now, before any module has a line of logic, because **the contract is the design**: it lists exactly what one module may ask of another.

**File: `src/Identity.Contracts/TasksTeams.Identity.Contracts.csproj`**
```xml
<Project Sdk="Microsoft.NET.Sdk">

  <ItemGroup>
    <ProjectReference Include="..\SharedKernel\TasksTeams.SharedKernel.csproj" />
  </ItemGroup>

</Project>
```
No packages, no ASP.NET Core: the architecture tests will check it.

**File: `src/Identity.Contracts/ICurrentUser.cs`**
```csharp
namespace TasksTeams.Identity.Contracts;

// The caller, as every module sees it. Built by the Identity module from the validated token; no module reads claims itself.
public interface ICurrentUser
{
    Guid Id { get; }
    string Username { get; }
    string? Email { get; }
    string? DisplayName { get; }
    IReadOnlySet<string> Roles { get; }
    IReadOnlySet<string> Scopes { get; }
    bool IsAdmin { get; }
}
```

**File: `src/Identity.Contracts/IIdentityApi.cs`**
```csharp
namespace TasksTeams.Identity.Contracts;

public sealed record UserSummary(Guid Id, string Username, string DisplayName);

public sealed record UserProfile(Guid Id, string Username, string Email, string DisplayName);

// What other modules may ask the Identity module. Three questions, all read-only; nobody sees the users table.
public interface IIdentityApi
{
    Task<IReadOnlyDictionary<Guid, UserSummary>> GetUsersAsync(IEnumerable<Guid> ids, CancellationToken ct);

    Task<UserProfile?> GetProfileAsync(Guid id, CancellationToken ct);

    Task<bool> ExistsAsync(Guid id, CancellationToken ct);
}
```

**File: `src/Identity.Contracts/AccessPolicies.cs`**
```csharp
namespace TasksTeams.Identity.Contracts;

// Names of the authorization policies. Effective permission is the intersection of the token's scope and the user's role.
// The Identity module defines what each name means; every other module only uses the names.
public static class AccessPolicies
{
    public const string Read = "TasksRead";
    public const string Write = "TasksWrite";
    public const string AdminWrite = "AdminWrite";
    public const string AdminOnly = "AdminOnly";
}
```
Four names, no logic. Teams and Tasks will write `Policies(AccessPolicies.Read)` on their endpoints; only Identity decides what "read" means (chapter 4).

**File: `src/Teams.Contracts/TasksTeams.Teams.Contracts.csproj`**
```xml
<Project Sdk="Microsoft.NET.Sdk">

  <ItemGroup>
    <ProjectReference Include="..\SharedKernel\TasksTeams.SharedKernel.csproj" />
  </ItemGroup>

</Project>
```

**File: `src/Teams.Contracts/TeamsContracts.cs`**
```csharp
using TasksTeams.SharedKernel;

namespace TasksTeams.Teams.Contracts;

public enum TeamLevel
{
    Member,
    Lead,
}

public enum AccessDecision
{
    Allowed,
    NotFound,
    Forbidden,
}

// The facts about one user and one team. Role is null when the user is not a member.
public sealed record TeamAccessInfo(bool Exists, string? Role)
{
    // The one rule for object-level access, shared by every module. A user who cannot see a team gets NotFound for
    // everything in it, so ids cannot be probed; a member who may see it but not change it gets Forbidden. Admins may do everything.
    public AccessDecision Decide(bool isAdmin, TeamLevel level)
    {
        if (!Exists || (Role is null && !isAdmin))
        {
            return AccessDecision.NotFound;
        }
        return level == TeamLevel.Lead && !isAdmin && Role != "lead" ? AccessDecision.Forbidden : AccessDecision.Allowed;
    }
}

public sealed record UserTeam(Guid TeamId, string Name, string Role);

// What other modules may ask the Teams module. Two questions, both read-only.
public interface ITeamsApi
{
    Task<TeamAccessInfo> GetAccessAsync(Guid teamId, Guid userId, CancellationToken ct);

    Task<IReadOnlyList<UserTeam>> GetTeamsOfUserAsync(Guid userId, CancellationToken ct);
}

[IntegrationEvent("teams.team-deleted.v1")]
public sealed record TeamDeleted(Guid TeamId, Guid? ActorId) : IIntegrationEvent;
```
`ITeamsApi.GetAccessAsync` returns **facts** (does the team exist, what is this user's role). The **rule** that turns facts into 404, 403 or "go ahead" is `Decide`, a plain method on the record, so Teams and Tasks cannot disagree about it. `TeamDeleted` is the event the Tasks module will react to in chapter 5.

**File: `src/Tasks.Contracts/TasksTeams.Tasks.Contracts.csproj`**
```xml
<Project Sdk="Microsoft.NET.Sdk">

  <ItemGroup>
    <ProjectReference Include="..\SharedKernel\TasksTeams.SharedKernel.csproj" />
  </ItemGroup>

</Project>
```

**File: `src/Tasks.Contracts/TasksContracts.cs`**
```csharp
using TasksTeams.SharedKernel;

namespace TasksTeams.Tasks.Contracts;

[IntegrationEvent("tasks.task-assigned.v1")]
public sealed record TaskAssigned(
    Guid TaskId,
    string Title,
    Guid ProjectId,
    Guid TeamId,
    Guid AssigneeId,
    Guid? PreviousAssigneeId,
    Guid ActorId) : IIntegrationEvent;

[IntegrationEvent("tasks.task-completed.v1")]
public sealed record TaskCompleted(
    Guid TaskId,
    string Title,
    Guid ProjectId,
    Guid TeamId,
    Guid CompletedBy,
    Guid CreatedBy,
    Guid? AssigneeId) : IIntegrationEvent;
```
The Tasks module offers no query interface (nobody else needs its data); it only announces two facts. Notifications has no contracts project at all: nothing asks it anything.

### Step 6. The four module shells
Each implementation project references only what it is allowed to (the diagram above). The `UsesAspNetCore` and `EmbeddedResource` lines prepare chapters 2 to 5: SQL files placed in `Migrations` and `Seed` become part of the compiled assembly.

**File: `src/Identity/TasksTeams.Identity.csproj`**
```xml
<Project Sdk="Microsoft.NET.Sdk">

  <PropertyGroup>
    <UsesAspNetCore>true</UsesAspNetCore>
  </PropertyGroup>

  <ItemGroup>
    <FrameworkReference Include="Microsoft.AspNetCore.App" />
    <PackageReference Include="FastEndpoints" />
    <PackageReference Include="Microsoft.AspNetCore.Authentication.JwtBearer" />
    <PackageReference Include="Npgsql.EntityFrameworkCore.PostgreSQL" />
  </ItemGroup>

  <ItemGroup>
    <ProjectReference Include="..\BuildingBlocks\TasksTeams.BuildingBlocks.csproj" />
    <ProjectReference Include="..\Identity.Contracts\TasksTeams.Identity.Contracts.csproj" />
  </ItemGroup>

  <ItemGroup>
    <EmbeddedResource Include="Migrations\*.sql" LogicalName="Migrations.%(Filename)%(Extension)" />
    <EmbeddedResource Include="Seed\*.sql" LogicalName="Seed.%(Filename)%(Extension)" />
  </ItemGroup>

</Project>
```
Identity references **only its own contracts** and the building blocks. `LogicalName` fixes the name of each embedded file (`Migrations.V001_init.sql`), so chapter 2 can find them without guessing how MSBuild would name them.

**File: `src/Identity/IdentityModule.cs`**
```csharp
using System.Reflection;

namespace TasksTeams.Identity;

internal static class ModuleInfo
{
    public const string Name = "Identity";
    public const string Schema = "identity";
}

// The public entry of the module: the Host calls it once at start-up. Everything else in this assembly is internal,
// even the endpoint classes: FastEndpoints finds them by scanning the assembly and does not need them to be public.
public static class IdentityModule
{
    public static Assembly Assembly => typeof(IdentityModule).Assembly;

    public static IServiceCollection AddIdentityModule(this IServiceCollection services) => services;
}
```
Two things in one file. `ModuleInfo` is `internal`: the compiler hides it from every other project. `IdentityModule` is the **only** public door of the module besides endpoints: one method the Host calls to register everything the module needs. Today it registers nothing.

**File: `src/Teams/TasksTeams.Teams.csproj`**
```xml
<Project Sdk="Microsoft.NET.Sdk">

  <PropertyGroup>
    <UsesAspNetCore>true</UsesAspNetCore>
  </PropertyGroup>

  <ItemGroup>
    <FrameworkReference Include="Microsoft.AspNetCore.App" />
    <PackageReference Include="FastEndpoints" />
    <PackageReference Include="Npgsql.EntityFrameworkCore.PostgreSQL" />
  </ItemGroup>

  <ItemGroup>
    <ProjectReference Include="..\BuildingBlocks\TasksTeams.BuildingBlocks.csproj" />
    <ProjectReference Include="..\Identity.Contracts\TasksTeams.Identity.Contracts.csproj" />
    <ProjectReference Include="..\Teams.Contracts\TasksTeams.Teams.Contracts.csproj" />
  </ItemGroup>

  <ItemGroup>
    <EmbeddedResource Include="Migrations\*.sql" LogicalName="Migrations.%(Filename)%(Extension)" />
    <EmbeddedResource Include="Seed\*.sql" LogicalName="Seed.%(Filename)%(Extension)" />
  </ItemGroup>

</Project>
```
Teams may use Identity's contract (to look up users) but has **no reference** to the Identity implementation, to Tasks or to Notifications.

**File: `src/Teams/TeamsModule.cs`**
```csharp
using System.Reflection;

namespace TasksTeams.Teams;

internal static class ModuleInfo
{
    public const string Name = "Teams";
    public const string Schema = "teams";
}

public static class TeamsModule
{
    public static Assembly Assembly => typeof(TeamsModule).Assembly;

    public static IServiceCollection AddTeamsModule(this IServiceCollection services) => services;
}
```

**File: `src/Tasks/TasksTeams.Tasks.csproj`**
```xml
<Project Sdk="Microsoft.NET.Sdk">

  <PropertyGroup>
    <UsesAspNetCore>true</UsesAspNetCore>
  </PropertyGroup>

  <ItemGroup>
    <FrameworkReference Include="Microsoft.AspNetCore.App" />
    <PackageReference Include="FastEndpoints" />
    <PackageReference Include="Npgsql.EntityFrameworkCore.PostgreSQL" />
  </ItemGroup>

  <ItemGroup>
    <ProjectReference Include="..\BuildingBlocks\TasksTeams.BuildingBlocks.csproj" />
    <ProjectReference Include="..\Identity.Contracts\TasksTeams.Identity.Contracts.csproj" />
    <ProjectReference Include="..\Teams.Contracts\TasksTeams.Teams.Contracts.csproj" />
    <ProjectReference Include="..\Tasks.Contracts\TasksTeams.Tasks.Contracts.csproj" />
  </ItemGroup>

  <ItemGroup>
    <EmbeddedResource Include="Migrations\*.sql" LogicalName="Migrations.%(Filename)%(Extension)" />
    <EmbeddedResource Include="Seed\*.sql" LogicalName="Seed.%(Filename)%(Extension)" />
  </ItemGroup>

</Project>
```

**File: `src/Tasks/TasksModule.cs`**
```csharp
using System.Reflection;

namespace TasksTeams.Tasks;

internal static class ModuleInfo
{
    public const string Name = "Tasks";
    public const string Schema = "tasks";
}

public static class TasksModule
{
    public static Assembly Assembly => typeof(TasksModule).Assembly;

    public static IServiceCollection AddTasksModule(this IServiceCollection services) => services;
}
```

**File: `src/Notifications/TasksTeams.Notifications.csproj`**
```xml
<Project Sdk="Microsoft.NET.Sdk">

  <PropertyGroup>
    <UsesAspNetCore>true</UsesAspNetCore>
  </PropertyGroup>

  <ItemGroup>
    <FrameworkReference Include="Microsoft.AspNetCore.App" />
    <PackageReference Include="FastEndpoints" />
    <PackageReference Include="Npgsql.EntityFrameworkCore.PostgreSQL" />
  </ItemGroup>

  <ItemGroup>
    <ProjectReference Include="..\BuildingBlocks\TasksTeams.BuildingBlocks.csproj" />
    <ProjectReference Include="..\Identity.Contracts\TasksTeams.Identity.Contracts.csproj" />
    <ProjectReference Include="..\Tasks.Contracts\TasksTeams.Tasks.Contracts.csproj" />
  </ItemGroup>

  <ItemGroup>
    <EmbeddedResource Include="Migrations\*.sql" LogicalName="Migrations.%(Filename)%(Extension)" />
  </ItemGroup>

</Project>
```
Notifications references Tasks' contracts (it consumes `TaskAssigned` and `TaskCompleted`) but not Teams': it does not need anything from Teams. A missing arrow is as informative as a present one.

**File: `src/Notifications/NotificationsModule.cs`**
```csharp
using System.Reflection;

namespace TasksTeams.Notifications;

internal static class ModuleInfo
{
    public const string Name = "Notifications";
    public const string Schema = "notifications";
}

public static class NotificationsModule
{
    public static Assembly Assembly => typeof(NotificationsModule).Assembly;

    public static IServiceCollection AddNotificationsModule(this IServiceCollection services) => services;
}
```

### Step 7. The Host: the one project that sees everything
The Host is the **composition root**: the place where all parts are plugged together. It is the only project allowed to reference every module, and the architecture tests will check that it only uses the module entry classes, not their insides.

**File: `src/Host/TasksTeams.Host.csproj`**
```xml
<Project Sdk="Microsoft.NET.Sdk.Web">

  <ItemGroup>
    <PackageReference Include="FastEndpoints" />
  </ItemGroup>

  <ItemGroup>
    <ProjectReference Include="..\BuildingBlocks\TasksTeams.BuildingBlocks.csproj" />
    <ProjectReference Include="..\Identity.Contracts\TasksTeams.Identity.Contracts.csproj" />
    <ProjectReference Include="..\Teams.Contracts\TasksTeams.Teams.Contracts.csproj" />
    <ProjectReference Include="..\Identity\TasksTeams.Identity.csproj" />
    <ProjectReference Include="..\Teams\TasksTeams.Teams.csproj" />
    <ProjectReference Include="..\Tasks\TasksTeams.Tasks.csproj" />
    <ProjectReference Include="..\Notifications\TasksTeams.Notifications.csproj" />
  </ItemGroup>

</Project>
```
`Microsoft.NET.Sdk.Web` makes this the runnable web application.

**File: `src/Host/appsettings.json`**
```json
{
  "Urls": "http://127.0.0.1:8000",
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft.AspNetCore": "Warning"
    }
  },
  "AllowedHosts": "localhost;127.0.0.1"
}
```
The key is `Urls`, the same key the Docker image will set in chapter 6 (a value in `appsettings.json` beats the `ASPNETCORE_URLS` variable, a trap the single-project backend also met). `AllowedHosts` makes the API refuse requests whose `Host` header is not local.

**File: `src/Host/Problems/ValidationProblems.cs`**
```csharp
using System.Text.Json;
using FluentValidation.Results;
using TasksTeams.BuildingBlocks.Problems;

namespace TasksTeams.Host.Problems;

public static class ValidationProblems
{
    // Plugged into FastEndpoints. A rule of ours that fails becomes a 422 with errors[]. A failure without an error code
    // did not come from our rules: the JSON, a route value or a query value could not be read, which is a 400.
    public static object Build(List<ValidationFailure> failures, HttpContext context, int status)
    {
        if (failures.All(f => string.IsNullOrEmpty(f.ErrorCode)))
        {
            status = StatusCodes.Status400BadRequest;
            context.Response.StatusCode = status;
        }
        var errors = failures
            .Where(f => f.PropertyName != "SerializerErrors")
            .Select(f => new FieldError(ToPointer(f.PropertyName),
                status == StatusCodes.Status400BadRequest ? "is unknown or has the wrong type" : f.ErrorMessage))
            .ToList();
        var detail = status == StatusCodes.Status400BadRequest
            ? "The request could not be read: the JSON is malformed, or a field, path value or query value is unknown or has the wrong type."
            : "One or more fields are invalid.";
        return ProblemResponses.Build(context, status, detail, errors: errors.Count == 0 ? null : errors);
    }

    // "Name" becomes "/name", "Items[0].Title" becomes "/items[0]/title"; a failure about the whole body has no name and becomes "".
    private static string ToPointer(string propertyName) =>
        propertyName.Length == 0
            ? ""
            : "/" + string.Join('/', propertyName.Split('.').Select(JsonNamingPolicy.CamelCase.ConvertName));
}
```
FastEndpoints validates request bodies with FluentValidation. This function turns its failures into the contract's `errors[]` list with JSON Pointers (`/name`). It lives in the Host because it is the only project that deals with FastEndpoints' pipeline configuration.

**File: `src/Host/Endpoints/HealthEndpoint.cs`**
```csharp
using FastEndpoints;

namespace TasksTeams.Host.Endpoints;

public sealed record HealthResponse(string Status, string Version);

// GET /health: public, so Docker and load balancers can call it without a token. Chapter 2 adds the database check.
public sealed class HealthEndpoint : EndpointWithoutRequest<HealthResponse>
{
    public override void Configure()
    {
        Get("/health");
        AllowAnonymous();
    }

    public override Task HandleAsync(CancellationToken ct) =>
        Send.OkAsync(new HealthResponse("ok", "1.0.0"), ct);
}
```
One class is one operation (the "REPR" pattern: request, endpoint, response). `Configure` says which route and that no token is needed; `HandleAsync` answers.

**File: `src/Host/Program.cs`**
```csharp
using System.Text.Json.Serialization;
using FastEndpoints;
using TasksTeams.BuildingBlocks.Problems;
using TasksTeams.Host.Problems;
using TasksTeams.Identity;
using TasksTeams.Notifications;
using TasksTeams.Tasks;
using TasksTeams.Teams;

var builder = WebApplication.CreateBuilder(args);

// Logs as one JSON object per line, easy for a log collector to read.
builder.Logging.ClearProviders();
builder.Logging.AddJsonConsole();

// Limits that stop one client from using all the server's memory or connections (OWASP API4).
builder.WebHost.ConfigureKestrel(kestrel =>
{
    kestrel.AddServerHeader = false;
    kestrel.Limits.MaxRequestBodySize = 1_048_576;
    kestrel.Limits.MaxRequestHeadersTotalSize = 32 * 1024;
    kestrel.Limits.RequestHeadersTimeout = TimeSpan.FromSeconds(15);
});

// Each module registers itself with one call. The Host never reaches into a module's internals.
builder.Services.AddIdentityModule().AddTeamsModule().AddTasksModule().AddNotificationsModule();

// FastEndpoints scans these assemblies for endpoint classes: the Host's own and one per module.
builder.Services.AddFastEndpoints(options => options.Assemblies =
[
    typeof(Program).Assembly,
    IdentityModule.Assembly,
    TeamsModule.Assembly,
    TasksModule.Assembly,
    NotificationsModule.Assembly,
]);
builder.Services.AddExceptionHandler<ProblemExceptionHandler>();
builder.Services.AddProblemDetails();

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages(ProblemResponses.WriteStatusCodeAsync);
app.UseFastEndpoints(config =>
{
    config.Errors.StatusCode = StatusCodes.Status422UnprocessableEntity;
    config.Errors.ContentType = "application/problem+json";
    config.Errors.ResponseBuilder = ValidationProblems.Build;
    config.Serializer.Options.UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow;
});

app.Run();
```
Read it top to bottom. The `using` lines name only **module entry namespaces** (`TasksTeams.Identity` and so on), never `TasksTeams.Teams.Data`. `AddIdentityModule().AddTeamsModule()...` chains because each method returns the `IServiceCollection`. `AddFastEndpoints` is told which assemblies hold endpoints: FastEndpoints searches by reflection, and a module assembly that nobody points at would silently contribute zero endpoints (a classic mistake in modular monoliths). The request pipeline is short today: exception handler, status-code pages (so an unknown route is a problem document), FastEndpoints. `UnmappedMemberHandling.Disallow` makes an unknown JSON field an error (OWASP API3).

### Step 8. The architecture tests
The folder `tests/ArchitectureTests` (created in Step 1) holds a test project: a normal project that references the code it checks.

**File: `tests/ArchitectureTests/TasksTeams.ArchitectureTests.csproj`**
```xml
<Project Sdk="Microsoft.NET.Sdk">

  <PropertyGroup>
    <IsPackable>false</IsPackable>
  </PropertyGroup>

  <ItemGroup>
    <PackageReference Include="Microsoft.NET.Test.Sdk" />
    <PackageReference Include="xunit" />
    <PackageReference Include="xunit.runner.visualstudio" />
    <PackageReference Include="NetArchTest.Rules" />
  </ItemGroup>

  <ItemGroup>
    <Using Include="Xunit" />
  </ItemGroup>

  <ItemGroup>
    <ProjectReference Include="..\..\src\SharedKernel\TasksTeams.SharedKernel.csproj" />
    <ProjectReference Include="..\..\src\Identity.Contracts\TasksTeams.Identity.Contracts.csproj" />
    <ProjectReference Include="..\..\src\Identity\TasksTeams.Identity.csproj" />
    <ProjectReference Include="..\..\src\Teams.Contracts\TasksTeams.Teams.Contracts.csproj" />
    <ProjectReference Include="..\..\src\Teams\TasksTeams.Teams.csproj" />
    <ProjectReference Include="..\..\src\Tasks.Contracts\TasksTeams.Tasks.Contracts.csproj" />
    <ProjectReference Include="..\..\src\Tasks\TasksTeams.Tasks.csproj" />
    <ProjectReference Include="..\..\src\Notifications\TasksTeams.Notifications.csproj" />
    <ProjectReference Include="..\..\src\Host\TasksTeams.Host.csproj" />
  </ItemGroup>

</Project>
```
xUnit is the test framework; `NetArchTest.Rules` reads the compiled assemblies and answers questions such as "does any type in this assembly depend on that namespace?". The `<Using Include="Xunit" />` item adds `using Xunit;` to every file in the project, so `[Fact]` resolves without a using line (xUnit 2 does not add it by itself).

**File: `tests/ArchitectureTests/ModuleBoundaryTests.cs`**
```csharp
using System.Reflection;
using NetArchTest.Rules;
using TasksTeams.Host.Endpoints;
using TasksTeams.Identity;
using TasksTeams.Identity.Contracts;
using TasksTeams.Notifications;
using TasksTeams.SharedKernel;
using TasksTeams.Tasks;
using TasksTeams.Tasks.Contracts;
using TasksTeams.Teams;
using TasksTeams.Teams.Contracts;

namespace TasksTeams.ArchitectureTests;

// The rules of the modular monolith as tests. The compiler already refuses a reference that is not in a .csproj;
// these tests catch the rest: a reference added by mistake, a public type that should be internal, a contract that grew a framework type.
public sealed class ModuleBoundaryTests
{
    private const string SharedKernel = "TasksTeams.SharedKernel";
    private const string BuildingBlocks = "TasksTeams.BuildingBlocks";

    private static readonly string[] ModuleNames = ["Identity", "Teams", "Tasks", "Notifications"];

    private static readonly Assembly[] ModuleAssemblies =
    [
        IdentityModule.Assembly,
        TeamsModule.Assembly,
        TasksModule.Assembly,
        NotificationsModule.Assembly,
    ];

    private static readonly Assembly[] ContractAssemblies =
    [
        typeof(ICurrentUser).Assembly,
        typeof(ITeamsApi).Assembly,
        typeof(TaskAssigned).Assembly,
    ];

    // For each module implementation: the only TasksTeams assemblies its code may use.
    private static readonly Dictionary<string, string[]> AllowedReferences = new()
    {
        ["TasksTeams.Identity"] = [SharedKernel, BuildingBlocks, "TasksTeams.Identity.Contracts"],
        ["TasksTeams.Teams"] = [SharedKernel, BuildingBlocks, "TasksTeams.Identity.Contracts", "TasksTeams.Teams.Contracts"],
        ["TasksTeams.Tasks"] =
            [SharedKernel, BuildingBlocks, "TasksTeams.Identity.Contracts", "TasksTeams.Teams.Contracts", "TasksTeams.Tasks.Contracts"],
        ["TasksTeams.Notifications"] = [SharedKernel, BuildingBlocks, "TasksTeams.Identity.Contracts", "TasksTeams.Tasks.Contracts"],
    };

    [Fact]
    public void Module_implementations_reference_only_allowed_projects()
    {
        foreach (var module in ModuleAssemblies)
        {
            var name = module.GetName().Name!;
            var illegal = ProjectReferencesOf(module).Except(AllowedReferences[name]).ToArray();
            Assert.True(illegal.Length == 0, $"{name} references {string.Join(", ", illegal)}");
        }
    }

    [Fact]
    public void Contracts_reference_only_the_shared_kernel()
    {
        foreach (var contracts in ContractAssemblies)
        {
            var illegal = ProjectReferencesOf(contracts).Except([SharedKernel]).ToArray();
            Assert.True(illegal.Length == 0, $"{contracts.GetName().Name} references {string.Join(", ", illegal)}");
        }
    }

    [Fact]
    public void Contracts_are_framework_free()
    {
        foreach (var contracts in ContractAssemblies)
        {
            var result = Types.InAssembly(contracts)
                .That().AreClasses().Or().AreInterfaces()
                .ShouldNot().HaveDependencyOnAny("Microsoft.EntityFrameworkCore", "Npgsql", "Microsoft.AspNetCore", "FastEndpoints")
                .GetResult();
            Assert.True(result.IsSuccessful, Failing(result));
        }
    }

    [Fact]
    public void Module_internals_are_not_public()
    {
        foreach (var module in ModuleAssemblies)
        {
            // The only public type of a module is its entry class. Endpoints, data and handlers are internal.
            var leaked = module.GetExportedTypes()
                .Where(t => !t.Name.EndsWith("Module", StringComparison.Ordinal))
                .Select(t => t.FullName!)
                .ToArray();
            Assert.True(leaked.Length == 0, $"{module.GetName().Name} exposes {string.Join(", ", leaked)}");
        }
    }

    [Fact]
    public void Modules_do_not_depend_on_other_modules_internals()
    {
        foreach (var module in ModuleAssemblies)
        {
            var own = module.GetName().Name!["TasksTeams.".Length..];
            var forbidden = ModuleNames.Where(other => other != own).SelectMany(InternalsOf).ToArray();
            var result = Types.InAssembly(module)
                .That().AreClasses().Or().AreInterfaces()
                .ShouldNot().HaveDependencyOnAny(forbidden)
                .GetResult();
            Assert.True(result.IsSuccessful, $"{own}: {Failing(result)}");
        }
    }

    [Fact]
    public void Events_are_sealed_and_have_a_versioned_name()
    {
        var events = new[] { typeof(EntityChanged).Assembly, typeof(ITeamsApi).Assembly, typeof(TaskAssigned).Assembly }
            .SelectMany(assembly => assembly.GetTypes())
            .Where(type => type.IsClass && typeof(IIntegrationEvent).IsAssignableFrom(type))
            .ToArray();
        Assert.NotEmpty(events);
        foreach (var type in events)
        {
            Assert.True(type.IsSealed, $"{type.Name} must be sealed");
            var attribute = type.GetCustomAttribute<IntegrationEventAttribute>();
            Assert.True(attribute is not null, $"{type.Name} needs [IntegrationEvent(\"...\")]");
            Assert.Matches(@"^[a-z]+\.[a-z-]+\.v[0-9]+$", attribute!.Name);
        }
    }

    [Fact]
    public void Host_does_not_use_module_data_or_handlers()
    {
        var forbidden = ModuleNames.SelectMany(InternalsOf).ToArray();
        var result = Types.InAssembly(typeof(HealthEndpoint).Assembly)
            .That().AreClasses().Or().AreInterfaces()
            .ShouldNot().HaveDependencyOnAny(forbidden)
            .GetResult();
        Assert.True(result.IsSuccessful, Failing(result));
    }

    // The namespaces that hold a module's private parts. Nobody outside the module may depend on them.
    private static string[] InternalsOf(string module) =>
    [
        $"TasksTeams.{module}.Data",
        $"TasksTeams.{module}.Endpoints",
        $"TasksTeams.{module}.Handlers",
    ];

    private static string[] ProjectReferencesOf(Assembly assembly) =>
        assembly.GetReferencedAssemblies()
            .Select(reference => reference.Name!)
            .Where(name => name.StartsWith("TasksTeams.", StringComparison.Ordinal))
            .ToArray();

    private static string Failing(TestResult result) =>
        "Failing types: " + string.Join(", ", result.FailingTypeNames ?? []);
}
```
The seven tests, in plain words:

| Test | Rule it guards | Tool |
|------|----------------|------|
| `Module_implementations_reference_only_allowed_projects` | A module may use only its own contracts, other modules' **contracts**, the shared kernel and building blocks | reflection on the compiled references |
| `Contracts_reference_only_the_shared_kernel` | A contract never depends on an implementation | reflection |
| `Contracts_are_framework_free` | A contract mentions no EF Core, Npgsql or ASP.NET type | NetArchTest |
| `Module_internals_are_not_public` | Only the module entry class is public | reflection |
| `Modules_do_not_depend_on_other_modules_internals` | No type of one module uses another module's `.Data`, `.Endpoints` or `.Handlers` namespace | NetArchTest |
| `Events_are_sealed_and_have_a_versioned_name` | Every event is a sealed class with a name like `tasks.task-assigned.v1` | reflection |
| `Host_does_not_use_module_data_or_handlers` | The composition root plugs modules in, it does not reach into them | NetArchTest |

A subtle point about the first test: the compiler records a reference in the compiled file **only if the code uses it**. An unused project reference leaves no trace, so the test checks "nothing outside the allow-list is used", which is the question that matters.

## Run it
Folder: `monolith`. Shell: PowerShell (macOS and Linux: Terminal).

1. Build the solution (the first build downloads the NuGet packages, so it takes a while):
   ```powershell
   dotnet build
   ```
   Expected: the last lines are `    0 Warning(s)` and `    0 Error(s)`.
2. Run the architecture tests:
   ```powershell
   dotnet test
   ```
   Expected: a summary line `Passed!  - Failed: 0, Passed: 7, Skipped: 0, Total: 7`.
3. Start the Host. It keeps running and uses this terminal, so leave it open:
   ```powershell
   dotnet run --project src/Host
   ```
   Expected (typical): log lines that include `Now listening on: http://127.0.0.1:8000`.
4. Open a **second** terminal, go to the `monolith` folder (`cd monolith`, with the path you used in Step 1) and call the Host. On Windows PowerShell type `curl.exe` (plain `curl` is a PowerShell alias of another command); on macOS and Linux `curl` works:
   ```powershell
   curl.exe http://127.0.0.1:8000/health
   curl.exe -i http://127.0.0.1:8000/v1/nothing
   ```
5. Stop the Host with Ctrl+C in the first terminal.

**Predict before you run.** (1) What will `GET /health` print? (2) What status line, content type and `title` will the second request show? (3) If you add `<ProjectReference Include="..\Tasks\TasksTeams.Tasks.csproj" />` to `TasksTeams.Teams.csproj` and use a Tasks type in Teams, which test fails and with which message?

Expected output (typical):
```text
{"status":"ok","version":"1.0.0"}
```
and for the unknown route, headers that include
```text
HTTP/1.1 404 Not Found
Content-Type: application/problem+json
```
with a body whose members are `type` (ending `/not-found`), `title` `Not found`, `status` 404, `instance` `/v1/nothing` and a `traceId`. `dotnet test` should end with a summary line that says `Passed!` and a total of 7 tests.

Expected output (typical), the tail of `dotnet build`, then of `dotnet test`, then the body of the unknown route:
```text
    0 Warning(s)
    0 Error(s)
Passed!  - Failed: 0, Passed: 7, Skipped: 0, Total: 7
{"type":"https://code101.example/problems/not-found","title":"Not found","status":404,"instance":"/v1/nothing","traceId":"<trace id>"}
```

Answer to (3): `Module_implementations_reference_only_allowed_projects` fails with `TasksTeams.Teams references TasksTeams.Tasks`. Teams could not even use the type before you added the reference (the compiler refuses); the test is the safety net for the case when someone adds the reference *and* the code.

## How it works
1. **Two assemblies per module.** `Teams.Contracts` is the reception desk, `Teams` is the department. Other modules can reference the first and never the second, so "I only needed one small thing" cannot silently become a dependency on a whole database model.
2. **The compiler is the first guard.** A `ProjectReference` is the only way to use another project's code. No reference, no compile. That costs nothing at run time.
3. **The tests are the second guard.** They run in seconds and encode the rules a person would otherwise check in review: allow-lists, `internal` by default, contracts without frameworks.
4. **`internal` by default.** Everything that is not a contract or the module entry class is invisible outside its assembly, **including the endpoint classes**: FastEndpoints finds them by scanning the assembly with reflection, so they do not have to be public. (If your first run finds no routes, this is the first thing to check: see "Common mistakes".) A test limits the public surface of a module to one class.
5. **The Host composes.** It calls `AddXModule()` and lists assemblies for scanning. In chapter 2 it will also hold `GET /v1/me`, which needs two modules at once.
6. **Misconception to drop:** "a modular monolith is just a monolith with folders". Folders are a suggestion. A module is a boundary somebody can break only by editing a project file or a test, and both show up in review.

## Try it
The starter is in `exercise/starter`, the solution in `exercise/solution`. Copy the file `exercise/starter/tests/ArchitectureTests/EndpointRulesTests.cs` into your own `monolith/tests/ArchitectureTests` folder (it is a new file, nothing is replaced).

1. **Guided.** Open `EndpointRulesTests.cs`. Fill `TODO 1`: every class in the Host's `TasksTeams.Host.Endpoints` namespace whose name ends with `Endpoint` must be sealed. Run `dotnet test`; the test should pass.
2. **Change.** Fill `TODO 2`: apply the same rule to the four module assemblies (they have no endpoints yet, so it passes, but it will guard chapters 2 to 5). Hint: the namespace is the assembly name plus `.Endpoints`.
3. **Stretch (no single answer).** Write down, in words, a rule that forbids `DbContext` (from `Microsoft.EntityFrameworkCore`) to be used outside the `.Data` namespace of each module. Which NetArchTest predicates would you combine? What would the rule miss (think of lambdas and generic types)?

Expected result of 1 and 2: both tests pass; with the `throw new NotImplementedException()` lines still in place they fail.

<details><summary>Solution</summary>

**File: `tests/ArchitectureTests/EndpointRulesTests.cs`**
```csharp
using System.Reflection;
using NetArchTest.Rules;
using TasksTeams.Host.Endpoints;
using TasksTeams.Identity;
using TasksTeams.Notifications;
using TasksTeams.Tasks;
using TasksTeams.Teams;

namespace TasksTeams.ArchitectureTests;

public sealed class EndpointRulesTests
{
    private static readonly Assembly[] ModuleAssemblies =
    [
        IdentityModule.Assembly,
        TeamsModule.Assembly,
        TasksModule.Assembly,
        NotificationsModule.Assembly,
    ];

    [Fact]
    public void Host_endpoints_are_sealed()
    {
        var result = Types.InAssembly(typeof(HealthEndpoint).Assembly)
            .That().ResideInNamespace("TasksTeams.Host.Endpoints").And().HaveNameEndingWith("Endpoint")
            .Should().BeSealed()
            .GetResult();
        Assert.True(result.IsSuccessful, string.Join(", ", result.FailingTypeNames ?? []));
    }

    [Fact]
    public void Module_endpoints_are_sealed()
    {
        foreach (var module in ModuleAssemblies)
        {
            var result = Types.InAssembly(module)
                .That().ResideInNamespace($"{module.GetName().Name}.Endpoints").And().HaveNameEndingWith("Endpoint")
                .Should().BeSealed()
                .GetResult();
            Assert.True(result.IsSuccessful, string.Join(", ", result.FailingTypeNames ?? []));
        }
    }
}
```
The predicates (`That`, `And`) choose the types; `Should().BeSealed()` states the rule; `GetResult().IsSuccessful` is the verdict. For the stretch: combine `Types.InAssembly(...)`, `DoNotResideInNamespace(...)` and `HaveDependencyOn("Microsoft.EntityFrameworkCore")`. NetArchTest sees dependencies that appear in signatures, fields and method bodies, but not what a generic type argument hides at run time, so treat the result as a strong hint, not a proof.

</details>

## Check yourself
1. Name the three kinds of project in a module and what each may reference. <details><summary>Answer</summary>`X.Contracts` (the shared kernel only), `X` (its own contracts, other modules' contracts, shared kernel, building blocks), and the Host that references all implementations but may use only their entry classes.</details>
2. Why does `Contracts_reference_only_the_shared_kernel` compare against an allow-list instead of searching for a forbidden name? <details><summary>Answer</summary>A new module added next month would not be in a block-list; an allow-list fails for anything unexpected, which is the safe default.</details>
3. A colleague makes `TeamsDbContext` public "to reuse it in Tasks". Which tests can catch it and which mistake do they not catch? <details><summary>Answer</summary>`Module_internals_are_not_public` catches the visibility. A project reference from Tasks to the Teams implementation is caught by the allow-list test. Copying the SQL query into Tasks is not caught by any test here; chapter 2 adds a test for SQL across schemas.</details>
4. **Predict:** what happens to `Module_internals_are_not_public` if you add a public class `Helpers` to the `TasksTeams.Teams` namespace? <details><summary>Answer</summary>It fails with a message that starts `TasksTeams.Teams exposes TasksTeams.Teams.Helpers`.</details>

## Common mistakes
| Symptom or error text | Cause | Fix |
|---|---|---|
| `NETSDK1045` (typical message: "The current .NET SDK does not support targeting .NET 11.0") | The installed SDK is older than 11 | Install .NET SDK 11.0.100 or newer and open a new terminal; check `dotnet --version` |
| `NU1010` (typical message: "The following PackageReference items do not define a corresponding PackageVersion item") | A project names a package that is missing from `Directory.Packages.props` | Add the `PackageVersion` line or fix the name |
| `error CS0246` (typical message: "The type or namespace name 'Data' does not exist in the namespace 'TasksTeams.Teams'") | You used another module's internals without a reference | That is the boundary working: ask the other module for a contract method instead |
| `Failed to bind to address http://127.0.0.1:8000` (typical message, "address already in use") | Another program uses port 8000 (another backend, an old Host) | Stop it; one backend at a time |
| `TasksTeams.Teams references TasksTeams.Tasks` (the message of our own test) | A reference to another module's implementation was added | Remove the reference; move the need into `Tasks.Contracts` |
| A module contributes no routes although it has endpoints | Its assembly is not listed in `AddFastEndpoints`, or (first run only) FastEndpoints did not discover `internal` endpoint classes | Add `XModule.Assembly` to the list in `Program.cs`; if all assemblies are listed, make the endpoint classes `public` and report it |
| `dotnet test` finds 0 tests | The test project is not in the solution, or you ran the command in the wrong folder | Run it in the `monolith` folder; check that `tests/ArchitectureTests` is listed in `TasksTeams.slnx` |

## Best practice
Make the boundary executable: a rule that is only in a document will be broken within a year, a rule that fails the build will not. Source: Design 301 and C# 301 lessons linked above; NetArchTest documentation https://github.com/BenMorris/NetArchTest.

## Going further
- Read the TDD sections 4 and 5 (ADR-01 to ADR-03) and compare with your answer to the stretch exercise.
- The single-project version of the same product is [backend-dotnet](../../../backend-dotnet/README.md); open its `Security/TeamAccess.cs` and notice what it reads (the `teams` tables directly). Chapter 2 replaces that with a contract call.
- Compare this solution layout with [backend-microservices](../../../backend-microservices/README.md): the contracts projects are what become service APIs.

## Summary
- You explained why folders are not boundaries and built ten projects where a reference is the only way to use another project.
- You wrote the contracts of three modules and the event vocabulary before any logic.
- You wrote seven architecture tests and predicted which one fails for a forbidden reference.
- You started the Host with a health endpoint and RFC 9457 problem details.

## Next lesson
02. Teams module and data ownership: a schema per module, SQL migrations, the first real endpoints, the outbox table and a sign-in stand-in.

---
track: capstone
level: 301
phase: 2
phase_name: teams
lesson: 02
title: "Teams module and data ownership"
time: 150 min
prerequisites: [capstone-backend-monolith-01, capstone-backend-dotnet-02]
versions: { dotnet_sdk: "11.0.100", ef_core: "11.0.0", npgsql: "11.0.0", fastendpoints: "9.0.0", postgres: "17", keycloak: "26.8.2" }
verified: 2026-12-07 on Windows 11
source: capstones/backend-monolith/source/phase-2-teams/02-teams-and-data-ownership/
assets: []
---

# 02. Teams module and data ownership


## What you will be able to do
By the end of this lesson you will be able to:
- **design** a schema per module and explain why a foreign key across schemas is forbidden;
- **write** a module with its own `DbContext`, entities, SQL migrations and endpoints, and a migrator that applies them at start;
- **replace** a cross-module join with a contract call and a cross-module cascade with an event;
- **predict** what a user sees (404, 403, 201) from the object-level rule `TeamAccessInfo.Decide`, and **prove** with `psql` that the runtime role cannot touch another module's tables.

## Recap
1. Which seven rules does `ModuleBoundaryTests` check, in one sentence each? <details><summary>Answer</summary>Allowed project references; contracts reference only the shared kernel; contracts are framework free; only the module entry class is public; no use of another module's `.Data`, `.Endpoints` or `.Handlers`; events are sealed and versioned; the Host does not reach into modules.</details>
2. Why is `TeamAccessInfo.Decide` a method of the contract record and not code inside the Teams module? <details><summary>Answer</summary>Teams and Tasks must apply the same rule (404 for strangers, 403 for non-leads); sharing the rule in the contract means they cannot drift.</details>
3. What does `[IntegrationEvent("teams.team-deleted.v1")]` give you that the class name does not? <details><summary>Answer</summary>A name that stays stable on the wire and in database rows even if the C# class is renamed.</details>

## Why it matters
In the old building every department kept its papers in one big cabinet with a master key. A clerk from Tasks could "just look" at Teams' folders, and after a few years nobody could change a Teams folder without asking Tasks. In this chapter each department gets its own **filing cabinet (a PostgreSQL schema)** with its own lock. Departments may call the desk of another department (a contract) or leave a note in its mailbox (an event). They may not open its cabinet. Foreign keys across cabinets are the clearest picture of "opening the cabinet", so they are the first thing we give up, and the chapter shows what replaces them.

## What you will build
- The **Identity** data side: schema `identity`, table `users`, `IIdentityApi`, `GET /v1/users`, and a development-only sign-in stand-in (`X-Dev-User: alice|bob|carol`).
- The whole **Teams** module: schema `teams` with tables `teams` and `team_members`, an outbox table and an idempotency table; `ITeamsApi`; eight endpoints (teams: list, create, read, patch, delete; members: list, put, remove); events recorded in the outbox.
- A **migrator** that applies each module's embedded SQL files at start-up with an admin role; a **runtime role** that cannot change anything but rows.
- `GET /health` with the database check, and `GET /v1/me` in the Host, composed from two contracts.
- Two more architecture tests that read the SQL files.

The Tasks and Notifications modules stay empty until chapters 3 and 5. The conformance script cannot pass yet (no projects or tasks), so the check is `curl`.

## Before you start
- **Previous work:** chapter 01 finished, so the folder `monolith` holds the ten projects and `dotnet test` passes. If you skipped it, copy the finished chapter 01 project into a new folder `monolith` (PowerShell; `<repo>` is your clone of https://github.com/Uee03/Code101 from the [README, section 2](../../README.md#2-get-the-code)):
  ```powershell
  New-Item -ItemType Directory -Force monolith | Out-Null
  Copy-Item -Recurse -Force "<repo>\capstones\backend-monolith\source\phase-1-skeleton\01-skeleton-and-modules\code\*" monolith\
  ```
  macOS and Linux: `mkdir -p monolith && cp -R "<repo>/capstones/backend-monolith/source/phase-1-skeleton/01-skeleton-and-modules/code/." monolith/`. (Replace `<repo>` with the real path, for example `C:\code\Code101`.)
- **Where you work:** the folder `monolith`. Every command runs inside it unless a step names another folder. Shell: PowerShell on Windows; macOS and Linux use the same commands, with `curl` instead of `curl.exe`, `cp` instead of `Copy-Item` and `python3` instead of `python`.
- **Tools** (install them as described in the [README, section 1](../../README.md#1-what-to-install)); check them before you start:

  | Tool | Check | Expected output |
  |------|-------|-----------------|
  | .NET SDK 11.0.100 or newer 11.0.x | `dotnet --version` | a number that starts with `11.0` |
  | Docker Desktop, engine running | `docker compose version` and `docker info` | `Docker Compose version v` and a number; `docker info` prints a `Server:` section and no `error during connect` |

  Python is not needed in this chapter.
- **Ports:** 5432 (Postgres), 8180 (Keycloak) and 8000 (the Host) must be free, and no other capstone stack may run (they share these ports and the network `tasksteams-net`). To find what holds a port see the [README, section 3](../../README.md#3-configure).
- **Time:** about 150 minutes, two sittings: break after Step 6 (the Identity data side works), resume at Step 7.
- **Source pack (optional):** every file is shown in full in this lesson, except the platform files named in Step 1. The finished code, the exercise starter and the solution are in the repository under `capstones/backend-monolith/source/phase-2-teams/02-teams-and-data-ownership/`.
- **Recommended reading, not required:** [Design 301 repository and unit of work](../../../../tutorials/design/301-super-hero-to-legendary/phase-1-application-patterns/02-repository-and-unit-of-work.md) and [Design 301 events, outbox and saga](../../../../tutorials/design/301-super-hero-to-legendary/phase-4-scale/13-events-outbox-saga.md).

New terms (see the [glossary](../../GLOSSARY.md)): **schema (PostgreSQL)**, **data ownership**, **migration**, **outbox**, **optimistic concurrency token**, **idempotency key**, **object-level authorization**.

## Steps
### Step 1. The infrastructure: Postgres, Keycloak and the roles
We reuse the platform's images and realm, but not its schema: our modules create their own. First create every folder this chapter needs. In `monolith` (Windows PowerShell):
```powershell
New-Item -ItemType Directory -Force db/init, keycloak, scripts, requests, src/BuildingBlocks/Http, src/BuildingBlocks/Data, src/BuildingBlocks/Messaging, src/Host/Properties, src/Identity/Data, src/Identity/Security, src/Identity/Endpoints, src/Identity/Migrations, src/Identity/Seed, src/Teams/Data, src/Teams/Endpoints, src/Teams/Migrations, src/Teams/Seed | Out-Null
```
macOS and Linux:
```bash
mkdir -p db/init keycloak scripts requests src/BuildingBlocks/Http src/BuildingBlocks/Data src/BuildingBlocks/Messaging src/Host/Properties src/Identity/Data src/Identity/Security src/Identity/Endpoints src/Identity/Migrations src/Identity/Seed src/Teams/Data src/Teams/Endpoints src/Teams/Migrations src/Teams/Seed
```
Expected: no output. Then create these files in `monolith`.

**File: `docker-compose.yml`**
```yaml
services:
  db:
    image: postgres:17-alpine
    environment:
      POSTGRES_DB: ${POSTGRES_DB}
      POSTGRES_USER: ${POSTGRES_USER}
      POSTGRES_PASSWORD: ${POSTGRES_PASSWORD}
    ports:
      - "127.0.0.1:${POSTGRES_PORT:-5432}:5432"
    volumes:
      - pg_data:/var/lib/postgresql/data
      - ./db/init:/docker-entrypoint-initdb.d:ro
    healthcheck:
      test: ["CMD-SHELL", "pg_isready -h 127.0.0.1 -U $$POSTGRES_USER -d $$POSTGRES_DB"]
      interval: 3s
      timeout: 3s
      retries: 30
      start_period: 5s
    networks:
      - tasksteams
  keycloak:
    image: quay.io/keycloak/keycloak:26.8.2
    command: ["start-dev", "--import-realm"]
    environment:
      KC_BOOTSTRAP_ADMIN_USERNAME: ${KEYCLOAK_ADMIN}
      KC_BOOTSTRAP_ADMIN_PASSWORD: ${KEYCLOAK_ADMIN_PASSWORD}
      KC_HOSTNAME: http://localhost:${KEYCLOAK_PORT:-8180}
      KC_HOSTNAME_BACKCHANNEL_DYNAMIC: "true"
      KC_HEALTH_ENABLED: "true"
    ports:
      - "127.0.0.1:${KEYCLOAK_PORT:-8180}:8080"
    volumes:
      - ./keycloak/realm-tasksteams.json:/opt/keycloak/data/import/realm-tasksteams.json:ro
    healthcheck:
      test: ["CMD", "bash", "-c", "exec 3<>/dev/tcp/127.0.0.1/9000 && printf 'GET /health/ready HTTP/1.1\\r\\nHost: localhost\\r\\nConnection: close\\r\\n\\r\\n' >&3 && grep -q UP <&3"]
      interval: 5s
      timeout: 5s
      retries: 60
      start_period: 30s
    networks:
      - tasksteams
networks:
  tasksteams:
    name: ${TASKS_NETWORK:-tasksteams-net}
volumes:
  pg_data:
```
This is the platform's Compose file with **one change**: the `db` service mounts `./db/init` (only the roles script) instead of the platform's `schema.sql` and `seed.sql`. Line by line: `image` pins Postgres 17; the `environment` block creates the database and the admin user `tasks_admin` from `.env`; `ports` publishes Postgres on the **loopback address only** (`127.0.0.1`), so nothing outside your machine can reach it; the volume `pg_data` keeps data between restarts; `docker-entrypoint-initdb.d` is a folder whose `.sql` files the Postgres image runs **once**, when the data volume is empty. Keycloak starts in `start-dev` mode (development only) and imports the realm file at first start. Both services join the network `tasksteams-net`.

**File: `.env.example`**
```text
# Disposable local practice only. Never reuse these values for a real system.
POSTGRES_DB=tasksteams
POSTGRES_USER=tasks_admin
POSTGRES_PASSWORD=tasks_admin_local_only
POSTGRES_PORT=5432
KEYCLOAK_ADMIN=kcadmin
KEYCLOAK_ADMIN_PASSWORD=kcadmin_local_only
KEYCLOAK_PORT=8180
TASKS_NETWORK=tasksteams-net
API_PORT=8000
TASKS_APP_PASSWORD=tasks_app_local_only
```
Copy it to `.env` in `monolith` (`Copy-Item .env.example .env`; macOS and Linux: `cp .env.example .env`; nothing is printed). `.env` is ignored by Git; only the example with fake values is committed. Change nothing in it: every key is explained in the table of the [README, section 3](../../README.md#3-configure). `API_PORT` and `TASKS_APP_PASSWORD` are used from chapter 6, and `TASKS_APP_PASSWORD` must equal the password in `db/init/01-roles.sql` below.

**File: `db/init/01-roles.sql`**
```sql
-- Runs once, when the Postgres data volume is empty (docker-entrypoint-initdb.d). The schemas, tables and grants are created
-- by the modules' own migrations at application start, with the admin role; this file only creates the limited runtime role.
-- Disposable local role: create it from a secret store in any real environment.
DO $$
BEGIN
    IF NOT EXISTS (SELECT FROM pg_roles WHERE rolname = 'tasks_app') THEN
        CREATE ROLE tasks_app LOGIN PASSWORD 'tasks_app_local_only';
    END IF;
END
$$;
```
Two database users, two jobs: `tasks_admin` (the Compose superuser) changes the structure; `tasks_app` only reads and writes rows. The role must exist **before** the migrations, because each migration ends with `GRANT ... TO tasks_app`. The password is fixed and fake, like the platform's.

Three platform files are copied unchanged and not repeated here (they are large or generated): the Keycloak realm `keycloak/realm-tasksteams.json`, the contract `openapi.yaml`, and the three helper scripts `scripts/conformance.py`, `scripts/call.py` and `scripts/show_token.py`. Copy them from the finished chapter 2 project of your clone of the repository. In `monolith`, PowerShell (set `$pack` to your clone first; the example is `C:\code\Code101`):
```powershell
$pack = "C:\code\Code101\capstones\backend-monolith\source\phase-2-teams\02-teams-and-data-ownership\code"
Copy-Item "$pack\keycloak\realm-tasksteams.json" keycloak\
Copy-Item "$pack\openapi.yaml" .
Copy-Item "$pack\scripts\*" scripts\
```
macOS and Linux:
```bash
pack="$HOME/code/Code101/capstones/backend-monolith/source/phase-2-teams/02-teams-and-data-ownership/code"
cp "$pack/keycloak/realm-tasksteams.json" keycloak/
cp "$pack/openapi.yaml" .
cp "$pack"/scripts/* scripts/
```
Expected: no output. Check: `Get-ChildItem scripts` lists `call.py`, `conformance.py` and `show_token.py`. You will use the realm in chapter 4 and the scripts from chapter 3 on; Keycloak starts now only because Compose starts it. (The same files exist in the platform and dotnet capstones, byte for byte; do not edit them.)

### Step 2. HTTP helpers shared by every module
These five small files go to `src/BuildingBlocks/Http`. They are the helpers of the single-project backend, moved into the shared project so that Teams and Tasks (chapter 3) use the same ETag and paging code.

**File: `src/BuildingBlocks/Http/Paged.cs`**
```csharp
namespace TasksTeams.BuildingBlocks.Http;

public sealed record PageInfo(int Limit, string? NextCursor);

public sealed record Paged<T>(IReadOnlyList<T> Items, PageInfo Page);
```
The contract's list shape: `{ "items": [...], "page": { "limit": n, "nextCursor": "..." | null } }`.

**File: `src/BuildingBlocks/Http/ETags.cs`**
```csharp
using System.Globalization;
using TasksTeams.BuildingBlocks.Problems;

namespace TasksTeams.BuildingBlocks.Http;

// A strong ETag is the quoted row version, for example "3". If-Match carries the version the client last saw.
public static class ETags
{
    public static string Format(int version) => $"\"{version}\"";

    public static void Set(HttpContext context, int version) => context.Response.Headers.ETag = Format(version);

    // Missing header: 428. Anything that is not a quoted number: 400.
    public static int RequireIfMatch(string? ifMatch)
    {
        if (string.IsNullOrWhiteSpace(ifMatch))
        {
            throw ProblemException.PreconditionRequired();
        }
        var text = ifMatch.Trim();
        if (text.Length > 2 && text[0] == '"' && text[^1] == '"'
            && int.TryParse(text.AsSpan(1, text.Length - 2), NumberStyles.None, CultureInfo.InvariantCulture, out var version))
        {
            return version;
        }
        throw ProblemException.BadRequest("If-Match must be an ETag from this API, for example \"3\".");
    }

    public static void EnsureCurrent(int current, int expected, string what)
    {
        if (current != expected)
        {
            throw ProblemException.PreconditionFailed($"The {what} changed since you read it (current version {current}).");
        }
    }

    // True when the client already holds this version (If-None-Match), so the server can answer 304.
    public static bool IsNotModified(string? ifNoneMatch, int version) =>
        ifNoneMatch is not null && ifNoneMatch.Split(',').Any(tag => tag.Trim() == Format(version));
}
```
An ETag is a label for "this version of the resource". The label here is the database row's `version` in quotes. `If-Match` is the client saying "change it only if it is still version 3".

**File: `src/BuildingBlocks/Http/Optional.cs`**
```csharp
using System.Text.Json;
using System.Text.Json.Serialization;

namespace TasksTeams.BuildingBlocks.Http;

// JSON Merge Patch (RFC 7396) must tell "field absent" (leave it) from "field is null" (clear it).
// A plain nullable property cannot, so PATCH requests use Optional<T>: IsSet is true when the field was in the JSON.
[JsonConverter(typeof(OptionalConverterFactory))]
public readonly record struct Optional<T>(T? Value, bool IsSet);

public sealed class OptionalConverterFactory : JsonConverterFactory
{
    public override bool CanConvert(Type type) => type.IsGenericType && type.GetGenericTypeDefinition() == typeof(Optional<>);

    public override JsonConverter CreateConverter(Type type, JsonSerializerOptions options) =>
        (JsonConverter)Activator.CreateInstance(typeof(OptionalConverter<>).MakeGenericType(type.GetGenericArguments()[0]))!;

    private sealed class OptionalConverter<T> : JsonConverter<Optional<T>>
    {
        public override Optional<T> Read(ref Utf8JsonReader reader, Type type, JsonSerializerOptions options) =>
            new(JsonSerializer.Deserialize<T>(ref reader, options), true);

        public override void Write(Utf8JsonWriter writer, Optional<T> value, JsonSerializerOptions options) =>
            JsonSerializer.Serialize(writer, value.Value, options);
    }
}
```
The JSON reader calls `Read` only for fields that are present, so `IsSet` is `true` exactly when the client sent the field; a missing field leaves the default `IsSet = false`.

**File: `src/BuildingBlocks/Http/ResponseHeaders.cs`**
```csharp
namespace TasksTeams.BuildingBlocks.Http;

public static class ResponseHeaders
{
    // Sets Location and, for versioned resources, ETag; adds Idempotent-Replayed when the answer is a replay.
    public static void Created(HttpContext http, string path, int? version, bool replayed)
    {
        http.Response.Headers.Location = $"{http.Request.Scheme}://{http.Request.Host}{path}";
        if (version is { } v)
        {
            ETags.Set(http, v);
        }
        if (replayed)
        {
            http.Response.Headers["Idempotent-Replayed"] = "true";
        }
    }
}
```

**File: `src/BuildingBlocks/Http/Paging.cs`**
```csharp
using System.Globalization;
using System.Text.Json;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using TasksTeams.BuildingBlocks.Data;
using TasksTeams.BuildingBlocks.Problems;

namespace TasksTeams.BuildingBlocks.Http;

// What a cursor holds: the sort value of the last item (when the sort has one) and its id.
public sealed record CursorData(string? Value, string Id);

// Keyset pagination: "give me the rows after the last one you saw", which stays stable while rows are added.
public static class Paging
{
    public const int DefaultLimit = 25;
    public const int MaxLimit = 100;

    public static int CheckLimit(int? limit) => limit switch
    {
        null => DefaultLimit,
        >= 1 and <= MaxLimit => limit.Value,
        _ => throw ProblemException.BadRequest($"limit must be between 1 and {MaxLimit}."),
    };

    // sort is "-createdAt" (the default), "createdAt", or any value in extra.
    public static string CheckSort(string? sort, params string[] extra)
    {
        sort ??= "-createdAt";
        return sort is "-createdAt" or "createdAt" || extra.Contains(sort)
            ? sort
            : throw ProblemException.BadRequest("sort is not one of the allowed values.");
    }

    public static string Encode(string? value, string id) =>
        WebEncoders.Base64UrlEncode(JsonSerializer.SerializeToUtf8Bytes(new CursorData(value, id), JsonSerializerOptions.Web));

    public static CursorData Decode(string cursor)
    {
        try
        {
            var data = JsonSerializer.Deserialize<CursorData>(WebEncoders.Base64UrlDecode(cursor), JsonSerializerOptions.Web);
            return data is { Id.Length: > 0 } ? data : throw new FormatException();
        }
        catch (Exception ex) when (ex is FormatException or JsonException)
        {
            throw ProblemException.BadRequest("The cursor is not valid.");
        }
    }

    public static string FormatTime(DateTimeOffset value) => value.UtcDateTime.ToString("O", CultureInfo.InvariantCulture);

    public static string CreatedCursor(DateTimeOffset createdAt, Guid id) => Encode(FormatTime(createdAt), id.ToString());

    public static DateTimeOffset ParseTime(string? value) =>
        DateTimeOffset.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var time)
            ? time
            : throw ProblemException.BadRequest("The cursor is not valid.");

    public static Guid ParseId(string id) =>
        Guid.TryParse(id, out var guid) ? guid : throw ProblemException.BadRequest("The cursor is not valid.");

    // Rows after the cursor in createdAt order, ties broken by id.
    public static IQueryable<T> AfterCreatedCursor<T>(this IQueryable<T> query, string? cursor, bool descending)
        where T : class, ICreated
    {
        if (cursor is null)
        {
            return query;
        }
        var data = Decode(cursor);
        var at = ParseTime(data.Value);
        var id = ParseId(data.Id);
        return descending
            ? query.Where(x => x.CreatedAt < at || (x.CreatedAt == at && x.Id.CompareTo(id) < 0))
            : query.Where(x => x.CreatedAt > at || (x.CreatedAt == at && x.Id.CompareTo(id) > 0));
    }

    public static IOrderedQueryable<T> OrderByCreated<T>(this IQueryable<T> query, bool descending)
        where T : class, ICreated =>
        descending
            ? query.OrderByDescending(x => x.CreatedAt).ThenByDescending(x => x.Id)
            : query.OrderBy(x => x.CreatedAt).ThenBy(x => x.Id);

    // Reads limit + 1 rows: the extra row only tells us whether another page exists.
    public static async Task<Paged<TDto>> ToPageAsync<TRow, TDto>(IQueryable<TRow> ordered, int limit,
        Func<TRow, string> cursorOf, Func<TRow, TDto> map, CancellationToken ct)
    {
        var rows = await ordered.Take(limit + 1).ToListAsync(ct);
        var next = rows.Count > limit ? cursorOf(rows[limit - 1]) : null;
        return new Paged<TDto>(rows.Take(limit).Select(map).ToList(), new PageInfo(limit, next));
    }

    public static Task<Paged<T>> ToPageAsync<T>(IQueryable<T> ordered, int limit, Func<T, string> cursorOf,
        CancellationToken ct) =>
        ToPageAsync(ordered, limit, cursorOf, row => row, ct);
}
```
A *keyset cursor* remembers the last row you saw (its creation time and id) and asks for "the rows after that one". It does not skip rows when new ones arrive, unlike page numbers. The cursor is an opaque base64url string: clients never build or read it. Asking for `limit + 1` rows is the trick that tells whether a next page exists without a second `COUNT` query.

### Step 3. Data helpers: `ICreated`, `Like`, column naming
**File: `src/BuildingBlocks/Data/ICreated.cs`**
```csharp
namespace TasksTeams.BuildingBlocks.Data;

// What keyset paging needs from an entity: a creation time and a unique id to break ties.
public interface ICreated
{
    Guid Id { get; }
    DateTimeOffset CreatedAt { get; }
}
```

**File: `src/BuildingBlocks/Data/Like.cs`**
```csharp
namespace TasksTeams.BuildingBlocks.Data;

// Builds LIKE patterns from user text. Without escaping, a user could type % or _ and match more than they should.
// Pass EscapeChar as the third argument of EF.Functions.ILike, or the database ignores the backslashes.
public static class Like
{
    public const string EscapeChar = "\\";

    private static string Escape(string text) =>
        text.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");

    public static string Prefix(string text) => Escape(text) + "%";

    public static string Contains(string text) => "%" + Escape(text) + "%";
}
```

**File: `src/BuildingBlocks/Data/ModelBuilderExtensions.cs`**
```csharp
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;

namespace TasksTeams.BuildingBlocks.Data;

public static partial class ModelBuilderExtensions
{
    // Columns the database fills in (defaults and triggers). EF Core leaves them out of INSERT and UPDATE and reads the result back.
    // Version is also the concurrency token: UPDATE ... WHERE version = <the version the client saw>.
    public static ModelBuilder UseVersioned<TEntity>(this ModelBuilder model) where TEntity : class
    {
        var entity = model.Entity<TEntity>();
        entity.Property<int>("Version").IsConcurrencyToken().ValueGeneratedOnAddOrUpdate();
        entity.Property<DateTimeOffset>("CreatedAt").ValueGeneratedOnAdd();
        entity.Property<DateTimeOffset>("UpdatedAt").ValueGeneratedOnAddOrUpdate();
        return model;
    }

    // The tables use snake_case column names. Call this last, after every entity of the model is configured.
    public static ModelBuilder UseSnakeCaseColumns(this ModelBuilder model)
    {
        foreach (var property in model.Model.GetEntityTypes().SelectMany(e => e.GetProperties()))
        {
            property.SetColumnName(SnakeCase().Replace(property.Name, "$1_$2").ToLowerInvariant());
        }
        return model;
    }

    [GeneratedRegex("([a-z0-9])([A-Z])")]
    private static partial Regex SnakeCase();
}
```
An **optimistic concurrency token** is a column EF Core adds to the `WHERE` of every `UPDATE` (`... WHERE id = @id AND version = 3`). If someone else changed the row first, zero rows match and EF throws `DbUpdateConcurrencyException`, which `DbErrors` (chapter 1) turns into a 412. The database trigger (below) is what increments `version`.

### Step 4. The outbox write side and idempotency
**File: `src/BuildingBlocks/Messaging/OutboxMessage.cs`**
```csharp
using System.Reflection;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using TasksTeams.SharedKernel;

namespace TasksTeams.BuildingBlocks.Messaging;

// One row of a module's outbox table. The module writes it in the same transaction as its own data (chapter 5 delivers it).
public sealed class OutboxMessage
{
    public Guid Id { get; set; }
    public string Type { get; set; } = "";
    public string Payload { get; set; } = "{}";
    public DateTimeOffset OccurredAt { get; set; }
    public DateTimeOffset AvailableAt { get; set; }
    public int Attempts { get; set; }
    public string? LastError { get; set; }
    public DateTimeOffset? ProcessedAt { get; set; }
    public DateTimeOffset? DeadAt { get; set; }

    public static OutboxMessage From(IIntegrationEvent integrationEvent)
    {
        var type = integrationEvent.GetType();
        var name = type.GetCustomAttribute<IntegrationEventAttribute>()?.Name
                   ?? throw new InvalidOperationException($"{type.Name} has no [IntegrationEvent] name.");
        var now = DateTimeOffset.UtcNow;
        return new OutboxMessage
        {
            Id = Guid.CreateVersion7(),
            Type = name,
            Payload = JsonSerializer.Serialize(integrationEvent, type, JsonSerializerOptions.Web),
            OccurredAt = now,
            AvailableAt = now,
        };
    }
}

public static class OutboxExtensions
{
    // Adds the event to the module's own outbox. The same SaveChangesAsync that saves the entities saves the event,
    // in one transaction: either both exist or neither does.
    public static void Publish(this DbContext db, IIntegrationEvent integrationEvent) =>
        db.Set<OutboxMessage>().Add(OutboxMessage.From(integrationEvent));

    // True when the entity has changes that SaveChangesAsync would write, so no-op updates publish nothing.
    public static bool HasChanges(this DbContext db, object entity)
    {
        db.ChangeTracker.DetectChanges();
        return db.Entry(entity).State == EntityState.Modified;
    }

    // Maps the outbox table of this DbContext's schema (see V001_init.sql of Teams and Tasks).
    public static ModelBuilder MapOutbox(this ModelBuilder model)
    {
        var outbox = model.Entity<OutboxMessage>();
        outbox.ToTable("outbox_messages").HasKey(m => m.Id);
        outbox.Property(m => m.Payload).HasColumnType("jsonb");
        return model;
    }
}
```
The **transactional outbox** pattern solves "I changed my data and must tell others, but the tell can fail". Instead of sending, the module **writes the message into its own table in the same transaction** as the change. A separate worker (chapter 5) delivers it later. Either both the change and the message exist, or neither. `Publish` only adds a row to the change tracker: nothing is sent, nothing is saved until the endpoint calls `SaveChangesAsync`. `Guid.CreateVersion7()` makes ids that sort by creation time.

**File: `src/BuildingBlocks/Data/Idempotency.cs`**
```csharp
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using TasksTeams.BuildingBlocks.Problems;

namespace TasksTeams.BuildingBlocks.Data;

// A row of the module's idempotency_keys table (see V001_init.sql). The module never edits it by hand: Idempotency does.
public sealed class IdempotencyRecord
{
    public Guid UserId { get; set; }
    public string Key { get; set; } = "";
    public string RequestHash { get; set; } = "";
    public int? StatusCode { get; set; }
    public string? ResponseBody { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset ExpiresAt { get; set; }
}

// Idempotency-Key support for the create operations. The key row is written inside the same transaction as the new
// resource, so either both exist or neither does. A second request with the same key waits on the first one's row,
// then finds the stored response and replays it. Every module that has create operations owns its own idempotency_keys table.
public static class Idempotency
{
    public static ModelBuilder MapIdempotency(this ModelBuilder model)
    {
        var keys = model.Entity<IdempotencyRecord>();
        keys.ToTable("idempotency_keys").HasKey(k => new { k.UserId, k.Key });
        keys.Property(k => k.ResponseBody).HasColumnType("jsonb");
        keys.Property(k => k.CreatedAt).ValueGeneratedOnAdd();
        keys.Property(k => k.ExpiresAt).ValueGeneratedOnAdd();
        return model;
    }

    public static async Task<(T Value, bool Replayed)> RunAsync<T>(DbContext db, Guid userId, HttpContext http, string? key,
        object request, Func<Task<T>> create, CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        if (key is null)
        {
            var value = await create();
            await transaction.CommitAsync(ct);
            return (value, false);
        }
        // The schema name comes from the model (our own code), never from the request, so it is safe to put in the SQL text.
        var schema = db.Model.GetDefaultSchema() ?? throw new InvalidOperationException("The DbContext has no default schema.");
        var hash = Hash(http, request);
        var stored = await ReserveAsync(db, schema, userId, key, hash, ct);
        if (stored is not null)
        {
            return (JsonSerializer.Deserialize<T>(stored, JsonSerializerOptions.Web)!, true);
        }
        var created = await create();
        var body = JsonSerializer.Serialize(created, JsonSerializerOptions.Web);
        await db.Database.ExecuteSqlRawAsync(
            $"UPDATE {schema}.idempotency_keys SET status_code = 201, response_body = @body::jsonb WHERE user_id = @u AND key = @k",
            [new NpgsqlParameter("body", body), new NpgsqlParameter("u", userId), new NpgsqlParameter("k", key)], ct);
        await transaction.CommitAsync(ct);
        return (created, false);
    }

    // Returns the stored response body for a replay, or null when this request is the first one with the key.
    private static async Task<string?> ReserveAsync(DbContext db, string schema, Guid userId, string key, string hash,
        CancellationToken ct)
    {
        if (key.Length is < 8 or > 128)
        {
            throw ProblemException.Unprocessable("The Idempotency-Key must be 8 to 128 characters long.");
        }
        // A key whose 24 hours are over counts as new: the upsert resets it.
        var reserved = await db.Database.ExecuteSqlRawAsync(
            $"""
             INSERT INTO {schema}.idempotency_keys (user_id, key, request_hash) VALUES (@u, @k, @h)
             ON CONFLICT (user_id, key) DO UPDATE
                SET request_hash = EXCLUDED.request_hash, status_code = NULL, response_body = NULL,
                    created_at = now(), expires_at = now() + interval '24 hours'
              WHERE {schema}.idempotency_keys.expires_at < now()
             """,
            [new NpgsqlParameter("u", userId), new NpgsqlParameter("k", key), new NpgsqlParameter("h", hash)], ct);
        if (reserved == 1)
        {
            return null;
        }
        var row = await db.Set<IdempotencyRecord>().AsNoTracking().SingleAsync(k => k.UserId == userId && k.Key == key, ct);
        if (row.RequestHash != hash)
        {
            throw ProblemException.Unprocessable("The Idempotency-Key was already used with a different request.");
        }
        return row.ResponseBody ?? throw ProblemException.Conflict("A request with this Idempotency-Key is still being processed.");
    }

    private static string Hash(HttpContext http, object request)
    {
        var text = $"{http.Request.Method} {http.Request.Path}\n{JsonSerializer.Serialize(request, request.GetType(), JsonSerializerOptions.Web)}";
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text)));
    }
}
```
An **idempotency key** makes a retry safe: a client that did not see the answer sends the same `Idempotency-Key` again and gets the first answer back instead of a second team. The key row, the new data and the outbox rows commit together. If two requests with the same key race, the second `INSERT` waits for the first to commit (primary key), finds the row, and replays the stored response. Because the platform (and the single-project backend) kept this table in one shared schema, here **every module that creates things owns its own table**; the helper finds it with the schema name of the `DbContext`. The schema name is put into SQL text because identifiers cannot be parameters; it comes from our model, never from a request.

### Step 5. The migrator
**File: `src/BuildingBlocks/Data/SqlMigrator.cs`**
```csharp
using System.Reflection;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Options;
using Npgsql;

namespace TasksTeams.BuildingBlocks.Data;

// One module's migrations: the schema the module owns and the assembly whose embedded resources hold its SQL files.
public sealed record ModuleMigrations(string Schema, Assembly Assembly);

public sealed class DatabaseOptions
{
    public bool RunMigrations { get; init; }
    public bool Seed { get; init; }
}

// Applies every module's SQL files at start-up, with the admin connection (ConnectionStrings:Migrations).
// Files are embedded resources named "Migrations.V001_init.sql" and "Seed.S001_demo.sql"; each runs once, in name order,
// and is recorded in migrations.history. Seed files run only when Database:Seed is true.
public sealed partial class SqlMigrator(IEnumerable<ModuleMigrations> modules, IOptions<DatabaseOptions> options,
    IConfiguration configuration, ILogger<SqlMigrator> logger) : IHostedService
{
    private const long LockKey = 727001;

    public async Task StartAsync(CancellationToken ct)
    {
        if (!options.Value.RunMigrations)
        {
            logger.LogInformation("Migrations are off (Database:RunMigrations is false).");
            return;
        }
        var connectionString = configuration.GetConnectionString("Migrations")
            ?? throw new InvalidOperationException("ConnectionStrings:Migrations is required when Database:RunMigrations is true.");
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync(ct);
        // One application instance migrates at a time; the others wait here.
        await ExecuteAsync(connection, null, $"SELECT pg_advisory_lock({LockKey})", ct);
        try
        {
            await ExecuteAsync(connection, null,
                """
                CREATE SCHEMA IF NOT EXISTS migrations;
                CREATE TABLE IF NOT EXISTS migrations.history (
                    module text NOT NULL, version text NOT NULL, applied_at timestamptz NOT NULL DEFAULT now(),
                    PRIMARY KEY (module, version))
                """, ct);
            foreach (var module in modules)
            {
                await MigrateAsync(connection, module, ct);
            }
        }
        finally
        {
            await ExecuteAsync(connection, null, $"SELECT pg_advisory_unlock({LockKey})", ct);
        }
    }

    public Task StopAsync(CancellationToken ct) => Task.CompletedTask;

    private async Task MigrateAsync(NpgsqlConnection connection, ModuleMigrations module, CancellationToken ct)
    {
        // The schema name is written in our own code, but it ends up in SQL text, so it is checked anyway.
        if (!SchemaName().IsMatch(module.Schema))
        {
            throw new InvalidOperationException($"'{module.Schema}' is not a valid schema name.");
        }
        await ExecuteAsync(connection, null, $"CREATE SCHEMA IF NOT EXISTS {module.Schema}", ct);
        var applied = await AppliedAsync(connection, module.Schema, ct);
        var scripts = module.Assembly.GetManifestResourceNames()
            .Where(name => name.StartsWith("Migrations.", StringComparison.Ordinal)
                           || (options.Value.Seed && name.StartsWith("Seed.", StringComparison.Ordinal)))
            .Order(StringComparer.Ordinal);
        foreach (var script in scripts)
        {
            if (applied.Contains(script))
            {
                continue;
            }
            await using var transaction = await connection.BeginTransactionAsync(ct);
            await ExecuteAsync(connection, transaction, ReadScript(module.Assembly, script), ct);
            await using var record = new NpgsqlCommand(
                "INSERT INTO migrations.history (module, version) VALUES (@m, @v)", connection, transaction);
            record.Parameters.AddWithValue("m", module.Schema);
            record.Parameters.AddWithValue("v", script);
            await record.ExecuteNonQueryAsync(ct);
            await transaction.CommitAsync(ct);
            logger.LogInformation("Applied {Schema} {Script}", module.Schema, script);
        }
    }

    private static async Task<HashSet<string>> AppliedAsync(NpgsqlConnection connection, string schema, CancellationToken ct)
    {
        await using var command = new NpgsqlCommand("SELECT version FROM migrations.history WHERE module = @m", connection);
        command.Parameters.AddWithValue("m", schema);
        var applied = new HashSet<string>();
        await using var reader = await command.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
        {
            applied.Add(reader.GetString(0));
        }
        return applied;
    }

    private static string ReadScript(Assembly assembly, string name)
    {
        using var stream = assembly.GetManifestResourceStream(name)
                           ?? throw new InvalidOperationException($"The embedded script {name} was not found.");
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }

    private static async Task ExecuteAsync(NpgsqlConnection connection, NpgsqlTransaction? transaction, string sql,
        CancellationToken ct)
    {
        await using var command = new NpgsqlCommand(sql, connection, transaction);
        await command.ExecuteNonQueryAsync(ct);
    }

    [GeneratedRegex("^[a-z][a-z_]{0,30}$")]
    private static partial Regex SchemaName();
}
```
A **migration** is a numbered SQL file that changes the database structure once. This migrator is 100 lines instead of a tool, because the capstone must not need `dotnet ef` to be written. Each module registers a `ModuleMigrations(schema, assembly)`. For each module the migrator creates the schema, reads the embedded files named `Migrations.*` (and `Seed.*` when `Database:Seed` is true), skips the ones recorded in `migrations.history` and runs the others **in name order, each in its own transaction**. A Postgres *advisory lock* makes two starting instances take turns. `IHostedService.StartAsync` completes before the web server accepts requests, so the schema is ready when the first request arrives. The history table is in its own schema `migrations`, which the runtime role gets no rights on.

**File: `src/BuildingBlocks/Data/BuildingBlocksServices.cs`**
```csharp
using Npgsql;

namespace TasksTeams.BuildingBlocks.Data;

public static class BuildingBlocksServices
{
    // Registers what every module shares: one pooled data source for the runtime user and the migrator.
    // Call it first: hosted services start in registration order, so the migrator finishes before anything that uses the tables.
    public static IServiceCollection AddBuildingBlocks(this IServiceCollection services, IConfiguration configuration)
    {
        var app = configuration.GetConnectionString("App")
                  ?? throw new InvalidOperationException("ConnectionStrings:App is required.");
        services.AddSingleton(_ => NpgsqlDataSource.Create(app));
        services.Configure<DatabaseOptions>(configuration.GetSection("Database"));
        services.AddHostedService<SqlMigrator>();
        return services;
    }
}
```
`NpgsqlDataSource` is Npgsql's connection pool object. All four modules' `DbContext`s share the same one, but each has its own model, so they still cannot see each other's tables in code. Missing settings stop start-up with a message (requirement M-28).

### Step 6. The Identity data side
The Identity module owns the `users` table. Create the folders `src/Identity/Data`, `src/Identity/Security`, `src/Identity/Endpoints`, `src/Identity/Migrations` and `src/Identity/Seed`.

**File: `src/Identity/Migrations/V001_init.sql`**
```sql
CREATE TABLE identity.users (
    id           uuid PRIMARY KEY,
    username     text        NOT NULL CHECK (length(btrim(username)) BETWEEN 1 AND 100),
    email        text        NOT NULL CHECK (position('@' IN email) > 1),
    display_name text        NOT NULL CHECK (length(btrim(display_name)) BETWEEN 1 AND 120),
    created_at   timestamptz NOT NULL DEFAULT now(),
    updated_at   timestamptz NOT NULL DEFAULT now()
);
CREATE UNIQUE INDEX users_username_key ON identity.users (lower(username));
CREATE UNIQUE INDEX users_email_key ON identity.users (lower(email));

-- Each schema owns its own copy of the helper functions it needs; no module calls another module's function.
CREATE FUNCTION identity.set_updated_at() RETURNS trigger LANGUAGE plpgsql AS $$
BEGIN
    IF NEW IS DISTINCT FROM OLD THEN
        NEW.updated_at := now();
    END IF;
    RETURN NEW;
END
$$;

CREATE TRIGGER trg_set_updated_at BEFORE UPDATE ON identity.users
    FOR EACH ROW EXECUTE FUNCTION identity.set_updated_at();

-- The runtime role may use the schema and read and write rows. It cannot change the schema.
GRANT USAGE ON SCHEMA identity TO tasks_app;
GRANT SELECT, INSERT, UPDATE ON identity.users TO tasks_app;
```
The columns and constraints are the platform's `users` table. Everything is prefixed `identity.`: the migrator already created the schema. The migration ends with the **grants**: `tasks_app` may use the schema and read, insert and update users, nothing else (no `DELETE`, no `CREATE`).

**File: `src/Identity/Seed/S001_demo_users.sql`**
```sql
-- Demo users. The ids are the Keycloak `sub` of the same users in the realm import: the id is the link, there is no other.
INSERT INTO identity.users (id, username, email, display_name) VALUES
    ('a11ce000-0000-4000-8000-000000000001', 'alice', 'alice@tasksteams.test', 'Alice Admin'),
    ('b0b00000-0000-4000-8000-000000000002', 'bob', 'bob@tasksteams.test', 'Bob Member'),
    ('ca401000-0000-4000-8000-000000000003', 'carol', 'carol@tasksteams.test', 'Carol Member')
ON CONFLICT DO NOTHING;
```

**File: `src/Identity/Data/User.cs`**
```csharp
namespace TasksTeams.Identity.Data;

// The row of identity.users. Only this module sees it; everybody else asks IIdentityApi.
internal sealed class User
{
    public Guid Id { get; set; }
    public string Username { get; set; } = "";
    public string Email { get; set; } = "";
    public string DisplayName { get; set; } = "";
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}
```

**File: `src/Identity/Data/IdentityDbContext.cs`**
```csharp
using Microsoft.EntityFrameworkCore;
using TasksTeams.BuildingBlocks.Data;

namespace TasksTeams.Identity.Data;

internal sealed class IdentityDbContext(DbContextOptions<IdentityDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        // Every table of this context lives in the schema "identity". No other module's context may name it.
        model.HasDefaultSchema(ModuleInfo.Schema);
        model.Entity<User>().ToTable("users");
        model.Entity<User>().Property(u => u.CreatedAt).ValueGeneratedOnAdd();
        model.Entity<User>().Property(u => u.UpdatedAt).ValueGeneratedOnAddOrUpdate();
        model.UseSnakeCaseColumns();
    }
}
```
A `DbContext` is EF Core's unit of work and map of tables. `HasDefaultSchema` is the line that gives this context exactly one schema. The class is `internal` and nothing in any other assembly can even name it.

**File: `src/Identity/Data/IdentityApi.cs`**
```csharp
using Microsoft.EntityFrameworkCore;
using TasksTeams.Identity.Contracts;

namespace TasksTeams.Identity.Data;

// The implementation of the Identity contract: three read-only questions answered from identity.users.
internal sealed class IdentityApi(IdentityDbContext db) : IIdentityApi
{
    public async Task<IReadOnlyDictionary<Guid, UserSummary>> GetUsersAsync(IEnumerable<Guid> ids, CancellationToken ct)
    {
        var wanted = ids.Distinct().ToArray();
        return await db.Users.AsNoTracking()
            .Where(u => wanted.Contains(u.Id))
            .Select(u => new UserSummary(u.Id, u.Username, u.DisplayName))
            .ToDictionaryAsync(u => u.Id, ct);
    }

    public Task<UserProfile?> GetProfileAsync(Guid id, CancellationToken ct) =>
        db.Users.AsNoTracking()
            .Where(u => u.Id == id)
            .Select(u => new UserProfile(u.Id, u.Username, u.Email, u.DisplayName))
            .SingleOrDefaultAsync(ct);

    public Task<bool> ExistsAsync(Guid id, CancellationToken ct) => db.Users.AnyAsync(u => u.Id == id, ct);
}
```
`GetUsersAsync` takes a **batch** of ids and answers with one query. Remember this shape: a call that takes one id per request would become a performance problem the day this module is a separate service (the "N+1 calls" trap). Chapter 6 comes back to it.

**File: `src/Identity/Endpoints/ListUsersEndpoint.cs`**
```csharp
using FastEndpoints;
using Microsoft.EntityFrameworkCore;
using TasksTeams.BuildingBlocks.Data;
using TasksTeams.BuildingBlocks.Http;
using TasksTeams.Identity.Contracts;
using TasksTeams.Identity.Data;

namespace TasksTeams.Identity.Endpoints;

internal sealed class ListUsersRequest
{
    public string? Q { get; set; }
    public int? Limit { get; set; }
    public string? Cursor { get; set; }
}

// GET /v1/users: find users, for example to add a team member. Ordered by id, so the cursor is just the last id.
internal sealed class ListUsersEndpoint(IdentityDbContext db) : Endpoint<ListUsersRequest, Paged<UserSummary>>
{
    public override void Configure()
    {
        Get("/v1/users");
        Policies(AccessPolicies.Read);
    }

    public override async Task HandleAsync(ListUsersRequest req, CancellationToken ct)
    {
        var limit = Paging.CheckLimit(req.Limit);
        var query = db.Users.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(req.Q))
        {
            var pattern = Like.Prefix(req.Q.Trim());
            query = query.Where(u => EF.Functions.ILike(u.Username, pattern, Like.EscapeChar)
                                     || EF.Functions.ILike(u.DisplayName, pattern, Like.EscapeChar));
        }
        if (req.Cursor is not null)
        {
            var after = Paging.ParseId(Paging.Decode(req.Cursor).Id);
            query = query.Where(u => u.Id.CompareTo(after) > 0);
        }
        var page = await Paging.ToPageAsync(
            query.OrderBy(u => u.Id).Select(u => new UserSummary(u.Id, u.Username, u.DisplayName)), limit,
            u => Paging.Encode(null, u.Id.ToString()), ct);
        await Send.OkAsync(page, ct);
    }
}
```
Notice that the endpoint class is `internal` and is still found: FastEndpoints scans the assembly. `Policies(AccessPolicies.Read)` names a policy; the next step defines what it means.

### Step 7. The sign-in stand-in and the Identity module entry
Chapter 4 teaches real tokens. Until then a handler that trusts a header lets you act as each user.

**File: `src/Identity/Security/CurrentUser.cs`**
```csharp
using System.Security.Claims;
using System.Text.Json;
using TasksTeams.Identity.Contracts;

namespace TasksTeams.Identity.Security;

// The caller, read from the claims of the access token (or of the stand-in identity in chapters 2 and 3).
internal sealed class CurrentUser : ICurrentUser
{
    public Guid Id { get; private init; }
    public string Username { get; private init; } = "";
    public string? Email { get; private init; }
    public string? DisplayName { get; private init; }
    public IReadOnlySet<string> Roles { get; private init; } = new HashSet<string>();
    public IReadOnlySet<string> Scopes { get; private init; } = new HashSet<string>();

    public bool IsAdmin => Roles.Contains("admin");

    public static CurrentUser From(ClaimsPrincipal principal)
    {
        var subject = principal.FindFirstValue("sub");
        return new CurrentUser
        {
            Id = Guid.TryParse(subject, out var id) ? id : Guid.Empty,
            Username = principal.FindFirstValue("preferred_username") ?? subject ?? "",
            Email = principal.FindFirstValue("email"),
            DisplayName = principal.FindFirstValue("name"),
            Roles = RealmRoles(principal.FindFirstValue("realm_access")),
            Scopes = (principal.FindFirstValue("scope") ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries).ToHashSet(),
        };
    }

    // Keycloak puts realm roles in the claim realm_access, a JSON object: {"roles":["admin"]}.
    private static HashSet<string> RealmRoles(string? realmAccess)
    {
        var roles = new HashSet<string>();
        if (string.IsNullOrEmpty(realmAccess))
        {
            return roles;
        }
        using var document = JsonDocument.Parse(realmAccess);
        if (document.RootElement.TryGetProperty("roles", out var list) && list.ValueKind == JsonValueKind.Array)
        {
            foreach (var role in list.EnumerateArray())
            {
                if (role.GetString() is { } name)
                {
                    roles.Add(name);
                }
            }
        }
        return roles;
    }
}
```
This is the implementation of `ICurrentUser` from the Identity contract. It reads the claim names Keycloak uses (`sub`, `preferred_username`, `email`, `name`, `scope`, and `realm_access` with the roles). Because it reads claims, not "who signed in", the stand-in and the real token share it.

**File: `src/Identity/Security/AccessPolicyRegistration.cs`**
```csharp
using Microsoft.AspNetCore.Authorization;
using TasksTeams.Identity.Contracts;

namespace TasksTeams.Identity.Security;

// What each policy name from Identity.Contracts means. Effective permission is the intersection of scope and role.
internal static class AccessPolicyRegistration
{
    public static void Add(AuthorizationOptions options)
    {
        options.AddPolicy(AccessPolicies.Read, p => p.RequireAuthenticatedUser().AddRequirements(new TokenRequirement("tasks:read")));
        options.AddPolicy(AccessPolicies.Write, p => p.RequireAuthenticatedUser().AddRequirements(new TokenRequirement("tasks:write")));
        options.AddPolicy(AccessPolicies.AdminWrite,
            p => p.RequireAuthenticatedUser().AddRequirements(new TokenRequirement("tasks:write", "admin")));
        options.AddPolicy(AccessPolicies.AdminOnly,
            p => p.RequireAuthenticatedUser().AddRequirements(new TokenRequirement("tasks:admin", "admin")));
    }
}

internal sealed record TokenRequirement(string Scope, string? Role = null) : IAuthorizationRequirement;

internal sealed class TokenRequirementHandler : AuthorizationHandler<TokenRequirement>
{
    protected override Task HandleRequirementAsync(AuthorizationHandlerContext context, TokenRequirement requirement)
    {
        var user = CurrentUser.From(context.User);
        if (!user.Scopes.Contains(requirement.Scope))
        {
            context.Fail(new AuthorizationFailureReason(this, $"The scope '{requirement.Scope}' is required."));
        }
        else if (requirement.Role is not null && !user.Roles.Contains(requirement.Role))
        {
            context.Fail(new AuthorizationFailureReason(this, $"The '{requirement.Role}' role is required."));
        }
        else
        {
            context.Succeed(requirement);
        }
        return Task.CompletedTask;
    }
}
```
Four **policies**, each a named rule: a valid caller **and** the right scope **and**, for the two admin ones, the `admin` role. Other modules only write the name (`AccessPolicies.Read`); this file is the only place that says what it means.

**File: `src/Identity/Security/DevAuthenticationHandler.cs`**
```csharp
using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;

namespace TasksTeams.Identity.Security;

// A stand-in for real sign-in, used only in chapters 2 and 3. The header X-Dev-User picks alice (default), bob or carol,
// with the same ids, roles and scopes the Keycloak realm gives them. Chapter 4 replaces it with real token validation.
// IdentityModule refuses to register it outside the Development environment.
internal sealed class DevAuthenticationHandler(IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger,
    UrlEncoder encoder) : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    public const string SchemeName = "Dev";

    private sealed record DevUser(string Id, string Email, string DisplayName, string Role);

    private static readonly Dictionary<string, DevUser> Users = new()
    {
        ["alice"] = new("a11ce000-0000-4000-8000-000000000001", "alice@tasksteams.test", "Alice Admin", "admin"),
        ["bob"] = new("b0b00000-0000-4000-8000-000000000002", "bob@tasksteams.test", "Bob Member", "member"),
        ["carol"] = new("ca401000-0000-4000-8000-000000000003", "carol@tasksteams.test", "Carol Member", "member"),
    };

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var name = Request.Headers["X-Dev-User"].FirstOrDefault() ?? "alice";
        if (!Users.TryGetValue(name, out var user))
        {
            return Task.FromResult(AuthenticateResult.Fail("Unknown dev user."));
        }
        var identity = new ClaimsIdentity(
        [
            new Claim("sub", user.Id),
            new Claim("preferred_username", name),
            new Claim("email", user.Email),
            new Claim("name", user.DisplayName),
            new Claim("scope", "openid tasks:read tasks:write tasks:admin"),
            new Claim("realm_access", $$"""{"roles":["{{user.Role}}"]}""", "JSON"),
        ], SchemeName);
        var ticket = new AuthenticationTicket(new ClaimsPrincipal(identity), SchemeName);
        return Task.FromResult(AuthenticateResult.Success(ticket));
    }
}
```
**Danger label:** this handler lets anybody claim to be anybody. It exists to let you run chapters 2 and 3 before identity is taught, and the module below refuses to register it unless the environment is `Development`. The three claim sets mirror what the Keycloak realm gives the three test users (the smoke client holds all three scopes; the role decides).

**File: `src/Identity/IdentityModule.cs`** (replaces the chapter 1 file)
```csharp
using System.Reflection;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using TasksTeams.BuildingBlocks.Data;
using TasksTeams.Identity.Contracts;
using TasksTeams.Identity.Data;
using TasksTeams.Identity.Security;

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

    public static IServiceCollection AddIdentityModule(this IServiceCollection services, IConfiguration configuration,
        IHostEnvironment environment)
    {
        services.AddDbContext<IdentityDbContext>((provider, options) =>
            options.UseNpgsql(provider.GetRequiredService<NpgsqlDataSource>()));
        services.AddScoped<IIdentityApi, IdentityApi>();
        services.AddSingleton(new ModuleMigrations(ModuleInfo.Schema, Assembly));

        // FastEndpoints creates every endpoint once at startup, when there is no request yet, so the user may be missing here.
        services.AddHttpContextAccessor();
        services.AddScoped<ICurrentUser>(provider =>
            CurrentUser.From(provider.GetRequiredService<IHttpContextAccessor>().HttpContext?.User ?? new ClaimsPrincipal()));

        services.AddAuthorization(AccessPolicyRegistration.Add);
        services.AddSingleton<IAuthorizationHandler, TokenRequirementHandler>();

        // Chapter 4 adds the real thing (Keycloak tokens) next to this stand-in and makes it the default.
        if (configuration["Auth:Mode"] != "Dev")
        {
            throw new InvalidOperationException("Until chapter 4 the only sign-in is the stand-in: set Auth:Mode to Dev.");
        }
        if (!environment.IsDevelopment())
        {
            throw new InvalidOperationException("Auth:Mode=Dev is allowed only in the Development environment.");
        }
        services.AddAuthentication(DevAuthenticationHandler.SchemeName)
            .AddScheme<AuthenticationSchemeOptions, DevAuthenticationHandler>(DevAuthenticationHandler.SchemeName, _ => { });
        return services;
    }
}
```
What the method wires, in order: the module's `DbContext` on the shared data source, the implementation of its contract (`IIdentityApi`), its migration set, a per-request `ICurrentUser`, the policies, and the stand-in sign-in with two guard clauses. **Scoped** services live for one request; `ICurrentUser` is scoped so each request sees its own caller.

### Step 8. The Teams data: migration, seed, entities, context
Create the folders `src/Teams/Data`, `src/Teams/Endpoints`, `src/Teams/Migrations` and `src/Teams/Seed`.

**File: `src/Teams/Migrations/V001_init.sql`**
```sql
CREATE TABLE teams.teams (
    id          uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    name        text        NOT NULL CHECK (length(btrim(name)) BETWEEN 1 AND 80),
    description text        NOT NULL DEFAULT '' CHECK (length(description) <= 500),
    created_by  uuid        NOT NULL,
    version     integer     NOT NULL DEFAULT 1,
    created_at  timestamptz NOT NULL DEFAULT now(),
    updated_at  timestamptz NOT NULL DEFAULT now()
);
CREATE UNIQUE INDEX teams_name_key ON teams.teams (lower(name));
CREATE INDEX teams_created_idx ON teams.teams (created_at DESC, id DESC);

-- user_id has no foreign key: users belong to the Identity module and live in another schema.
CREATE TABLE teams.team_members (
    team_id   uuid        NOT NULL REFERENCES teams.teams (id) ON DELETE CASCADE,
    user_id   uuid        NOT NULL,
    role      text        NOT NULL DEFAULT 'member' CHECK (role IN ('lead', 'member')),
    joined_at timestamptz NOT NULL DEFAULT now(),
    PRIMARY KEY (team_id, user_id)
);
CREATE INDEX team_members_user_idx ON teams.team_members (user_id);

-- The outbox: events of this module, written in the same transaction as the rows they describe. Chapter 5 delivers them.
CREATE TABLE teams.outbox_messages (
    id           uuid        PRIMARY KEY,
    seq          bigint      GENERATED ALWAYS AS IDENTITY,
    type         text        NOT NULL,
    payload      jsonb       NOT NULL,
    occurred_at  timestamptz NOT NULL DEFAULT now(),
    available_at timestamptz NOT NULL DEFAULT now(),
    attempts     integer     NOT NULL DEFAULT 0,
    last_error   text,
    processed_at timestamptz,
    dead_at      timestamptz
);
CREATE INDEX outbox_pending_idx ON teams.outbox_messages (seq) WHERE processed_at IS NULL AND dead_at IS NULL;

CREATE TABLE teams.idempotency_keys (
    user_id       uuid        NOT NULL,
    key           text        NOT NULL CHECK (length(key) BETWEEN 8 AND 128),
    request_hash  text        NOT NULL,
    status_code   integer,
    response_body jsonb,
    created_at    timestamptz NOT NULL DEFAULT now(),
    expires_at    timestamptz NOT NULL DEFAULT now() + interval '24 hours',
    PRIMARY KEY (user_id, key)
);
CREATE INDEX idempotency_expires_idx ON teams.idempotency_keys (expires_at);

-- Bumps `version` only when a column really changed, so a no-op PATCH keeps the same ETag.
CREATE FUNCTION teams.bump_version() RETURNS trigger LANGUAGE plpgsql AS $$
BEGIN
    IF NEW IS DISTINCT FROM OLD THEN
        NEW.version := OLD.version + 1;
    END IF;
    RETURN NEW;
END
$$;

CREATE FUNCTION teams.set_updated_at() RETURNS trigger LANGUAGE plpgsql AS $$
BEGIN
    IF NEW IS DISTINCT FROM OLD THEN
        NEW.updated_at := now();
    END IF;
    RETURN NEW;
END
$$;

-- BEFORE triggers of one event fire in name order: bump_version, then set_updated_at.
CREATE TRIGGER trg_bump_version BEFORE UPDATE ON teams.teams FOR EACH ROW EXECUTE FUNCTION teams.bump_version();
CREATE TRIGGER trg_set_updated_at BEFORE UPDATE ON teams.teams FOR EACH ROW EXECUTE FUNCTION teams.set_updated_at();

GRANT USAGE ON SCHEMA teams TO tasks_app;
GRANT SELECT, INSERT, UPDATE, DELETE ON teams.teams, teams.team_members, teams.outbox_messages, teams.idempotency_keys TO tasks_app;
```
Compare with the platform schema: `created_by` and `user_id` lost their `REFERENCES users`; `team_members` keeps its foreign key to `teams` (same schema, same owner). Two tables are new: `outbox_messages` (the module's outgoing mail; `seq` is an identity column that gives delivery order) and `idempotency_keys`. The partial index `outbox_pending_idx` contains only undelivered rows, so it stays small. Triggers keep `version` and `updated_at` right no matter which code path writes.

**File: `src/Teams/Seed/S001_demo_teams.sql`**
```sql
-- Demo teams and memberships. The user ids are those of the demo users in the Identity seed and the Keycloak realm.
INSERT INTO teams.teams (id, name, description, created_by) VALUES
    ('7ea00000-0000-4000-8000-000000000001', 'Platform Team', 'Builds and runs the shared platform.', 'a11ce000-0000-4000-8000-000000000001'),
    ('7ea00000-0000-4000-8000-000000000002', 'Mobile Team', 'Builds the phone apps.', 'a11ce000-0000-4000-8000-000000000001')
ON CONFLICT DO NOTHING;

INSERT INTO teams.team_members (team_id, user_id, role) VALUES
    ('7ea00000-0000-4000-8000-000000000001', 'a11ce000-0000-4000-8000-000000000001', 'lead'),
    ('7ea00000-0000-4000-8000-000000000001', 'b0b00000-0000-4000-8000-000000000002', 'member'),
    ('7ea00000-0000-4000-8000-000000000001', 'ca401000-0000-4000-8000-000000000003', 'member'),
    ('7ea00000-0000-4000-8000-000000000002', 'ca401000-0000-4000-8000-000000000003', 'lead'),
    ('7ea00000-0000-4000-8000-000000000002', 'b0b00000-0000-4000-8000-000000000002', 'member')
ON CONFLICT DO NOTHING;
```
The seed repeats the three user ids as plain values. Nothing checks them against `identity.users`: **that is the cost of the missing foreign key**, and the reason the ids come from one table in the TDD.

**File: `src/Teams/Data/Entities.cs`**
```csharp
using TasksTeams.BuildingBlocks.Data;

namespace TasksTeams.Teams.Data;

// Plain classes that mirror the tables of the schema "teams" (V001_init.sql). Nobody outside this module can see them.

internal sealed class Team : ICreated
{
    public Guid Id { get; set; }
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    public Guid CreatedBy { get; set; }
    public int Version { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public List<TeamMember> Members { get; set; } = [];
}

internal sealed class TeamMember
{
    public Guid TeamId { get; set; }
    public Guid UserId { get; set; }
    public string Role { get; set; } = "member";
    public DateTimeOffset JoinedAt { get; set; }
    public Team? Team { get; set; }
}
```
There is no `User` property on `TeamMember`: the member knows the id of a user, not the user.

**File: `src/Teams/Data/TeamsDbContext.cs`**
```csharp
using Microsoft.EntityFrameworkCore;
using TasksTeams.BuildingBlocks.Data;
using TasksTeams.BuildingBlocks.Messaging;

namespace TasksTeams.Teams.Data;

internal sealed class TeamsDbContext(DbContextOptions<TeamsDbContext> options) : DbContext(options)
{
    public DbSet<Team> Teams => Set<Team>();
    public DbSet<TeamMember> Members => Set<TeamMember>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        // Every table of this context lives in the schema "teams". No other module's context may name it.
        model.HasDefaultSchema(ModuleInfo.Schema);
        model.Entity<Team>().ToTable("teams");
        model.Entity<Team>().HasMany(t => t.Members).WithOne(m => m.Team).HasForeignKey(m => m.TeamId);
        model.Entity<TeamMember>().ToTable("team_members").HasKey(m => new { m.TeamId, m.UserId });
        model.Entity<TeamMember>().Property(m => m.JoinedAt).ValueGeneratedOnAdd();
        model.UseVersioned<Team>();
        model.MapOutbox();
        model.MapIdempotency();
        model.UseSnakeCaseColumns();
    }
}
```
`MapOutbox()` and `MapIdempotency()` add the two shared tables to this module's model, in this module's schema. `UseSnakeCaseColumns()` must be last: it renames the columns of every entity added before it.

**File: `src/Teams/Data/TeamsApi.cs`**
```csharp
using Microsoft.EntityFrameworkCore;
using TasksTeams.Teams.Contracts;

namespace TasksTeams.Teams.Data;

// The implementation of the Teams contract: two read-only questions answered from the schema "teams".
internal sealed class TeamsApi(TeamsDbContext db) : ITeamsApi
{
    public async Task<TeamAccessInfo> GetAccessAsync(Guid teamId, Guid userId, CancellationToken ct)
    {
        var found = await db.Teams.AsNoTracking()
            .Where(t => t.Id == teamId)
            .Select(t => new { Role = t.Members.Where(m => m.UserId == userId).Select(m => m.Role).FirstOrDefault() })
            .SingleOrDefaultAsync(ct);
        return found is null ? new TeamAccessInfo(false, null) : new TeamAccessInfo(true, found.Role);
    }

    public async Task<IReadOnlyList<UserTeam>> GetTeamsOfUserAsync(Guid userId, CancellationToken ct) =>
        await db.Members.AsNoTracking()
            .Where(m => m.UserId == userId)
            .OrderBy(m => m.Team!.Name)
            .Select(m => new UserTeam(m.TeamId, m.Team!.Name, m.Role))
            .ToListAsync(ct);
}
```

**File: `src/Teams/Data/TeamGuard.cs`**
```csharp
using TasksTeams.BuildingBlocks.Problems;
using TasksTeams.Identity.Contracts;
using TasksTeams.Teams.Contracts;

namespace TasksTeams.Teams.Data;

// Object-level authorization inside the Teams module. The rule itself is TeamAccessInfo.Decide (in the contracts),
// the same one the Tasks module applies, so the two modules cannot disagree.
internal sealed class TeamGuard(ITeamsApi teams, ICurrentUser user)
{
    public async Task RequireAsync(Guid teamId, TeamLevel level, CancellationToken ct)
    {
        var access = await teams.GetAccessAsync(teamId, user.Id, ct);
        switch (access.Decide(user.IsAdmin, level))
        {
            case AccessDecision.NotFound:
                throw ProblemException.NotFound("Team");
            case AccessDecision.Forbidden:
                throw ProblemException.Forbidden("Only a team lead or an admin can do this.");
        }
    }
}
```
**Object-level authorization** means checking the caller against *this* object (this team), not only against a role. The platform calls a user who is not in the team a stranger and answers **404** for everything in it, so ids cannot be probed; a member who may look but not change gets **403**. `TeamGuard` is the Teams module's own door guard; it asks its own contract, so the same code path serves Teams and (through `ITeamsApi`) Tasks.

### Step 9. The Teams endpoints
**File: `src/Teams/Endpoints/Dtos.cs`**
```csharp
using System.Linq.Expressions;
using TasksTeams.Teams.Data;

namespace TasksTeams.Teams.Endpoints;

internal sealed record TeamDto(
    Guid Id,
    string Name,
    string Description,
    int MemberCount,
    Guid CreatedBy,
    int Version,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);

internal sealed record MemberDto(Guid UserId, string Username, string DisplayName, string Role, DateTimeOffset JoinedAt);

// A member row before the user's name is added from the Identity module.
internal sealed record MemberRow(Guid UserId, string Role, DateTimeOffset JoinedAt);

// Requests that carry only an id from the route, or the route id plus the paging query parameters.
internal sealed class TeamIdRequest
{
    public Guid TeamId { get; set; }
}

internal sealed class MemberPageRequest
{
    public Guid TeamId { get; set; }
    public int? Limit { get; set; }
    public string? Cursor { get; set; }
}

// Entity to DTO mapping written as an expression tree, so EF Core turns it into a SELECT of just those columns.
internal static class TeamProjections
{
    public static readonly Expression<Func<Team, TeamDto>> ToTeam = t =>
        new TeamDto(t.Id, t.Name, t.Description, t.Members.Count, t.CreatedBy, t.Version, t.CreatedAt, t.UpdatedAt);
}
```
A **DTO** (data transfer object) is the shape that crosses the wire. It is not the entity: the entity has navigation properties and could grow columns the API must not leak (OWASP API3).

**File: `src/Teams/Endpoints/ListTeamsEndpoint.cs`**
```csharp
using FastEndpoints;
using Microsoft.EntityFrameworkCore;
using TasksTeams.BuildingBlocks.Data;
using TasksTeams.BuildingBlocks.Http;
using TasksTeams.Identity.Contracts;
using TasksTeams.Teams.Data;

namespace TasksTeams.Teams.Endpoints;

internal sealed class ListTeamsRequest
{
    public string? Q { get; set; }
    public string? Sort { get; set; }
    public int? Limit { get; set; }
    public string? Cursor { get; set; }
}

// GET /v1/teams: the caller's teams (admins see every team), filtered by name prefix and paged by cursor.
internal sealed class ListTeamsEndpoint(TeamsDbContext db, ICurrentUser user) : Endpoint<ListTeamsRequest, Paged<TeamDto>>
{
    public override void Configure()
    {
        Get("/v1/teams");
        Policies(AccessPolicies.Read);
    }

    public override async Task HandleAsync(ListTeamsRequest req, CancellationToken ct)
    {
        var limit = Paging.CheckLimit(req.Limit);
        var descending = Paging.CheckSort(req.Sort) == "-createdAt";
        var query = db.Teams.AsNoTracking();
        if (!user.IsAdmin)
        {
            var userId = user.Id;
            query = query.Where(t => t.Members.Any(m => m.UserId == userId));
        }
        if (!string.IsNullOrWhiteSpace(req.Q))
        {
            var pattern = Like.Prefix(req.Q.Trim());
            query = query.Where(t => EF.Functions.ILike(t.Name, pattern, Like.EscapeChar));
        }
        var ordered = query.AfterCreatedCursor(req.Cursor, descending).OrderByCreated(descending);
        var page = await Paging.ToPageAsync(ordered.Select(TeamProjections.ToTeam), limit,
            t => Paging.CreatedCursor(t.CreatedAt, t.Id), ct);
        await Send.OkAsync(page, ct);
    }
}
```

**File: `src/Teams/Endpoints/CreateTeamEndpoint.cs`**
```csharp
using FastEndpoints;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using TasksTeams.BuildingBlocks.Data;
using TasksTeams.BuildingBlocks.Http;
using TasksTeams.BuildingBlocks.Messaging;
using TasksTeams.BuildingBlocks.Problems;
using TasksTeams.Identity.Contracts;
using TasksTeams.SharedKernel;
using TasksTeams.Teams.Data;

namespace TasksTeams.Teams.Endpoints;

internal sealed class CreateTeamRequest
{
    public string Name { get; set; } = "";
    public string? Description { get; set; }
    public Guid? LeadUserId { get; set; }

    [FromHeader("Idempotency-Key", IsRequired = false)]
    public string? IdempotencyKey { get; set; }
}

internal sealed class CreateTeamValidator : Validator<CreateTeamRequest>
{
    public CreateTeamValidator()
    {
        RuleFor(x => x.Name)
            .Must(name => name.Trim().Length is >= 1 and <= 80)
            .WithMessage("must be between 1 and 80 characters");
        RuleFor(x => x.Description)
            .MaximumLength(500)
            .WithMessage("must be at most 500 characters");
    }
}

// POST /v1/teams (admin): the team and its first lead are written together, with the audit events, in one transaction.
internal sealed class CreateTeamEndpoint(TeamsDbContext db, ICurrentUser user, IIdentityApi identity)
    : Endpoint<CreateTeamRequest, TeamDto>
{
    public override void Configure()
    {
        Post("/v1/teams");
        Policies(AccessPolicies.AdminWrite);
    }

    public override async Task HandleAsync(CreateTeamRequest req, CancellationToken ct)
    {
        // The platform schema had a foreign key to users. Across modules there is no such thing: we ask the Identity contract.
        var leadId = req.LeadUserId ?? user.Id;
        if (!await identity.ExistsAsync(leadId, ct))
        {
            throw ProblemException.Unprocessable("The lead user does not exist.");
        }
        var (team, replayed) = await TasksTeams.BuildingBlocks.Data.Idempotency.RunAsync(db, user.Id, HttpContext, req.IdempotencyKey, req, async () =>
        {
            var entity = new Team { Name = req.Name.Trim(), Description = req.Description ?? "", CreatedBy = user.Id };
            entity.Members.Add(new TeamMember { UserId = leadId, Role = "lead" });
            db.Teams.Add(entity);
            db.Publish(EntityChanged.Create("team", entity.Id, AuditActions.Create, user.Id, new { name = entity.Name }));
            db.Publish(EntityChanged.Create("member", leadId, AuditActions.Create, user.Id, new { teamId = entity.Id, role = "lead" }));
            await db.SaveChangesAsync(ct);
            return await db.Teams.AsNoTracking().Where(t => t.Id == entity.Id).Select(TeamProjections.ToTeam).SingleAsync(ct);
        }, ct);
        ResponseHeaders.Created(HttpContext, $"/v1/teams/{team.Id}", team.Version, replayed);
        await Send.ResponseAsync(team, StatusCodes.Status201Created, ct);
    }
}
```
This is the template of every write in the capstone. In order: check the lead through a contract call (a stranger id gives 422); open a transaction through `Idempotency.RunAsync` (written with its full namespace in the code, because FastEndpoints' `Endpoint` base class has a method that is also called `Idempotency`); add the entities; `Publish` the events (they are only added to the change tracker); `SaveChangesAsync` writes the team, the lead membership **and the two outbox rows in one transaction**; commit. A duplicate name raises a unique violation, which `DbErrors` maps to 409 and which rolls everything back, including the events.

**File: `src/Teams/Endpoints/GetTeamEndpoint.cs`**
```csharp
using FastEndpoints;
using Microsoft.EntityFrameworkCore;
using TasksTeams.BuildingBlocks.Http;
using TasksTeams.Identity.Contracts;
using TasksTeams.Teams.Contracts;
using TasksTeams.Teams.Data;

namespace TasksTeams.Teams.Endpoints;

// GET /v1/teams/{teamId}: a team the caller belongs to (or any team for an admin), with its ETag.
internal sealed class GetTeamEndpoint(TeamsDbContext db, TeamGuard guard) : Endpoint<TeamIdRequest, TeamDto>
{
    public override void Configure()
    {
        Get("/v1/teams/{teamId}");
        Policies(AccessPolicies.Read);
    }

    public override async Task HandleAsync(TeamIdRequest req, CancellationToken ct)
    {
        await guard.RequireAsync(req.TeamId, TeamLevel.Member, ct);
        var team = await db.Teams.AsNoTracking().Where(t => t.Id == req.TeamId).Select(TeamProjections.ToTeam).SingleAsync(ct);
        ETags.Set(HttpContext, team.Version);
        await Send.OkAsync(team, ct);
    }
}
```

**File: `src/Teams/Endpoints/UpdateTeamEndpoint.cs`**
```csharp
using FastEndpoints;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using TasksTeams.BuildingBlocks.Data;
using TasksTeams.BuildingBlocks.Http;
using TasksTeams.BuildingBlocks.Messaging;
using TasksTeams.Identity.Contracts;
using TasksTeams.SharedKernel;
using TasksTeams.Teams.Contracts;
using TasksTeams.Teams.Data;

namespace TasksTeams.Teams.Endpoints;

internal sealed class UpdateTeamRequest
{
    public Guid TeamId { get; set; }

    [FromHeader("If-Match", IsRequired = false)]
    public string? IfMatch { get; set; }

    public Optional<string> Name { get; set; }
    public Optional<string> Description { get; set; }
}

internal sealed class UpdateTeamValidator : Validator<UpdateTeamRequest>
{
    public UpdateTeamValidator()
    {
        RuleFor(x => x).Must(x => x.Name.IsSet || x.Description.IsSet)
            .WithMessage("send at least one of name and description");
        When(x => x.Name.IsSet, () => RuleFor(x => x.Name.Value)
            .Must(name => name is not null && name.Trim().Length is >= 1 and <= 80)
            .OverridePropertyName("Name").WithMessage("must be between 1 and 80 characters"));
        When(x => x.Description.IsSet, () => RuleFor(x => x.Description.Value)
            .Must(text => text is not null && text.Length <= 500)
            .OverridePropertyName("Description").WithMessage("must be at most 500 characters"));
    }
}

// PATCH /v1/teams/{teamId} (lead or admin): JSON Merge Patch guarded by If-Match.
internal sealed class UpdateTeamEndpoint(TeamsDbContext db, ICurrentUser user, TeamGuard guard)
    : Endpoint<UpdateTeamRequest, TeamDto>
{
    public override void Configure()
    {
        Patch("/v1/teams/{teamId}");
        Policies(AccessPolicies.Write);
    }

    public override async Task HandleAsync(UpdateTeamRequest req, CancellationToken ct)
    {
        await guard.RequireAsync(req.TeamId, TeamLevel.Lead, ct);
        var expected = ETags.RequireIfMatch(req.IfMatch);
        var team = await db.Teams.SingleAsync(t => t.Id == req.TeamId, ct);
        ETags.EnsureCurrent(team.Version, expected, "team");
        var changes = new Dictionary<string, object?>();
        if (req.Name.IsSet)
        {
            team.Name = req.Name.Value!.Trim();
            changes["name"] = team.Name;
        }
        if (req.Description.IsSet)
        {
            team.Description = req.Description.Value!;
            changes["description"] = team.Description;
        }
        if (db.HasChanges(team))
        {
            db.Publish(EntityChanged.Create("team", team.Id, AuditActions.Update, user.Id, changes));
        }
        await db.SaveChangesAsync(ct);
        var updated = await db.Teams.AsNoTracking().Where(t => t.Id == req.TeamId).Select(TeamProjections.ToTeam).SingleAsync(ct);
        ETags.Set(HttpContext, updated.Version);
        await Send.OkAsync(updated, ct);
    }
}
```
The version is checked **twice**: once against the row just read (for a clear message with the current version) and again by EF Core inside the `UPDATE` itself (the concurrency token), which closes the small window between reading and writing. Only an update that really changed a column publishes an event.

**File: `src/Teams/Endpoints/DeleteTeamEndpoint.cs`**
```csharp
using FastEndpoints;
using Microsoft.EntityFrameworkCore;
using TasksTeams.BuildingBlocks.Messaging;
using TasksTeams.Identity.Contracts;
using TasksTeams.SharedKernel;
using TasksTeams.Teams.Contracts;
using TasksTeams.Teams.Data;

namespace TasksTeams.Teams.Endpoints;

// DELETE /v1/teams/{teamId} (admin): the database cascades to the members (same schema). The team's projects belong to the
// Tasks module, which removes them when it receives TeamDeleted (chapter 5). There is no foreign key across schemas.
internal sealed class DeleteTeamEndpoint(TeamsDbContext db, ICurrentUser user, TeamGuard guard) : Endpoint<TeamIdRequest>
{
    public override void Configure()
    {
        Delete("/v1/teams/{teamId}");
        Policies(AccessPolicies.AdminOnly);
    }

    public override async Task HandleAsync(TeamIdRequest req, CancellationToken ct)
    {
        await guard.RequireAsync(req.TeamId, TeamLevel.Lead, ct);
        var team = await db.Teams.SingleAsync(t => t.Id == req.TeamId, ct);
        db.Teams.Remove(team);
        db.Publish(EntityChanged.Create("team", team.Id, AuditActions.Delete, user.Id, new { name = team.Name }));
        db.Publish(new TeamDeleted(team.Id, user.Id));
        await db.SaveChangesAsync(ct);
        await Send.NoContentAsync(ct);
    }
}
```
This is where the cascade across modules disappears: the old `DELETE` removed the team's projects through a foreign key. Now the delete publishes `TeamDeleted`, and in chapter 5 the Tasks module reacts. Between the delete and the reaction, projects of a deleted team still exist but nobody can reach them (every access starts with a team lookup that now says 404).

**File: `src/Teams/Endpoints/ListMembersEndpoint.cs`**
```csharp
using FastEndpoints;
using Microsoft.EntityFrameworkCore;
using TasksTeams.BuildingBlocks.Http;
using TasksTeams.Identity.Contracts;
using TasksTeams.Teams.Contracts;
using TasksTeams.Teams.Data;

namespace TasksTeams.Teams.Endpoints;

// GET /v1/teams/{teamId}/members: ordered by join time, then user id; the cursor holds both.
// The names come from the Identity contract: this module stores only the user id.
internal sealed class ListMembersEndpoint(TeamsDbContext db, TeamGuard guard, IIdentityApi identity)
    : Endpoint<MemberPageRequest, Paged<MemberDto>>
{
    public override void Configure()
    {
        Get("/v1/teams/{teamId}/members");
        Policies(AccessPolicies.Read);
    }

    public override async Task HandleAsync(MemberPageRequest req, CancellationToken ct)
    {
        var limit = Paging.CheckLimit(req.Limit);
        await guard.RequireAsync(req.TeamId, TeamLevel.Member, ct);
        var query = db.Members.AsNoTracking().Where(m => m.TeamId == req.TeamId);
        if (req.Cursor is not null)
        {
            var data = Paging.Decode(req.Cursor);
            var joined = Paging.ParseTime(data.Value);
            var userId = Paging.ParseId(data.Id);
            query = query.Where(m => m.JoinedAt > joined || (m.JoinedAt == joined && m.UserId.CompareTo(userId) > 0));
        }
        var rows = await Paging.ToPageAsync(
            query.OrderBy(m => m.JoinedAt).ThenBy(m => m.UserId).Select(m => new MemberRow(m.UserId, m.Role, m.JoinedAt)),
            limit, m => Paging.Encode(Paging.FormatTime(m.JoinedAt), m.UserId.ToString()), ct);
        var users = await identity.GetUsersAsync(rows.Items.Select(m => m.UserId), ct);
        var items = rows.Items
            .Select(m => new MemberDto(m.UserId, users.GetValueOrDefault(m.UserId)?.Username ?? "unknown",
                users.GetValueOrDefault(m.UserId)?.DisplayName ?? "Unknown user", m.Role, m.JoinedAt))
            .ToList();
        await Send.OkAsync(new Paged<MemberDto>(items, rows.Page), ct);
    }
}
```
**The join that became two calls.** The single-project backend read member names with one SQL `JOIN users`. Here the page of members is read from `teams`, then **one** batched call to `IIdentityApi.GetUsersAsync` fetches the names for the whole page. One call per page, not one per row. A user missing from Identity shows as `unknown` instead of failing the list.

**File: `src/Teams/Endpoints/PutMemberEndpoint.cs`**
```csharp
using FastEndpoints;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using TasksTeams.BuildingBlocks.Messaging;
using TasksTeams.BuildingBlocks.Problems;
using TasksTeams.Identity.Contracts;
using TasksTeams.SharedKernel;
using TasksTeams.Teams.Contracts;
using TasksTeams.Teams.Data;

namespace TasksTeams.Teams.Endpoints;

internal sealed class PutMemberRequest
{
    public Guid TeamId { get; set; }

    public Guid UserId { get; set; }

    public string Role { get; set; } = "";
}

internal sealed class PutMemberValidator : Validator<PutMemberRequest>
{
    public PutMemberValidator()
    {
        RuleFor(x => x.Role).Must(role => role is "lead" or "member").WithMessage("must be lead or member");
    }
}

// PUT /v1/teams/{teamId}/members/{userId} (lead or admin): adds the member (201) or changes the role (200).
internal sealed class PutMemberEndpoint(TeamsDbContext db, ICurrentUser user, TeamGuard guard, IIdentityApi identity)
    : Endpoint<PutMemberRequest, MemberDto>
{
    public override void Configure()
    {
        Put("/v1/teams/{teamId}/members/{userId}");
        Policies(AccessPolicies.Write);
    }

    public override async Task HandleAsync(PutMemberRequest req, CancellationToken ct)
    {
        await guard.RequireAsync(req.TeamId, TeamLevel.Lead, ct);
        var profiles = await identity.GetUsersAsync([req.UserId], ct);
        if (!profiles.TryGetValue(req.UserId, out var profile))
        {
            throw ProblemException.NotFound("User");
        }
        var member = await db.Members.SingleOrDefaultAsync(m => m.TeamId == req.TeamId && m.UserId == req.UserId, ct);
        var added = member is null;
        if (member is null)
        {
            member = new TeamMember { TeamId = req.TeamId, UserId = req.UserId, Role = req.Role };
            db.Members.Add(member);
            db.Publish(EntityChanged.Create("member", req.UserId, AuditActions.Create, user.Id, new { teamId = req.TeamId, role = req.Role }));
        }
        else
        {
            if (member.Role == "lead" && req.Role != "lead" && !await HasAnotherLeadAsync(req.TeamId, req.UserId, ct))
            {
                throw ProblemException.Conflict("A team needs at least one lead.", "last_lead");
            }
            member.Role = req.Role;
            if (db.HasChanges(member))
            {
                db.Publish(EntityChanged.Create("member", req.UserId, AuditActions.Update, user.Id, new { teamId = req.TeamId, role = req.Role }));
            }
        }
        await db.SaveChangesAsync(ct);
        var dto = new MemberDto(req.UserId, profile.Username, profile.DisplayName, member.Role, member.JoinedAt);
        await Send.ResponseAsync(dto, added ? StatusCodes.Status201Created : StatusCodes.Status200OK, ct);
    }

    private Task<bool> HasAnotherLeadAsync(Guid teamId, Guid userId, CancellationToken ct) =>
        db.Members.AnyAsync(m => m.TeamId == teamId && m.Role == "lead" && m.UserId != userId, ct);
}
```
The platform's foreign key `team_members.user_id -> users` is replaced by `GetUsersAsync([req.UserId])`: an unknown user is a 404. This is a *check at write time*: it can race with a user deletion in Identity (there is no delete operation in the contract, which is why this is acceptable here).

**File: `src/Teams/Endpoints/RemoveMemberEndpoint.cs`**
```csharp
using FastEndpoints;
using Microsoft.EntityFrameworkCore;
using TasksTeams.BuildingBlocks.Messaging;
using TasksTeams.BuildingBlocks.Problems;
using TasksTeams.Identity.Contracts;
using TasksTeams.SharedKernel;
using TasksTeams.Teams.Contracts;
using TasksTeams.Teams.Data;

namespace TasksTeams.Teams.Endpoints;

internal sealed class RemoveMemberRequest
{
    public Guid TeamId { get; set; }
    public Guid UserId { get; set; }
}

// DELETE /v1/teams/{teamId}/members/{userId} (lead or admin): the last lead of a team cannot be removed.
internal sealed class RemoveMemberEndpoint(TeamsDbContext db, ICurrentUser user, TeamGuard guard) : Endpoint<RemoveMemberRequest>
{
    public override void Configure()
    {
        Delete("/v1/teams/{teamId}/members/{userId}");
        Policies(AccessPolicies.Write);
    }

    public override async Task HandleAsync(RemoveMemberRequest req, CancellationToken ct)
    {
        await guard.RequireAsync(req.TeamId, TeamLevel.Lead, ct);
        var member = await db.Members.SingleOrDefaultAsync(m => m.TeamId == req.TeamId && m.UserId == req.UserId, ct)
                     ?? throw ProblemException.NotFound("Member");
        if (member.Role == "lead"
            && !await db.Members.AnyAsync(m => m.TeamId == req.TeamId && m.Role == "lead" && m.UserId != req.UserId, ct))
        {
            throw ProblemException.Conflict("A team needs at least one lead.", "last_lead");
        }
        db.Members.Remove(member);
        db.Publish(EntityChanged.Create("member", req.UserId, AuditActions.Delete, user.Id, new { teamId = req.TeamId, role = member.Role }));
        await db.SaveChangesAsync(ct);
        await Send.NoContentAsync(ct);
    }
}
```

**File: `src/Teams/TeamsModule.cs`** (replaces the chapter 1 file)
```csharp
using System.Reflection;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using TasksTeams.BuildingBlocks.Data;
using TasksTeams.Teams.Contracts;
using TasksTeams.Teams.Data;

namespace TasksTeams.Teams;

internal static class ModuleInfo
{
    public const string Name = "Teams";
    public const string Schema = "teams";
}

public static class TeamsModule
{
    public static Assembly Assembly => typeof(TeamsModule).Assembly;

    public static IServiceCollection AddTeamsModule(this IServiceCollection services)
    {
        services.AddDbContext<TeamsDbContext>((provider, options) =>
            options.UseNpgsql(provider.GetRequiredService<NpgsqlDataSource>()));
        services.AddScoped<ITeamsApi, TeamsApi>();
        services.AddScoped<TeamGuard>();
        services.AddSingleton(new ModuleMigrations(ModuleInfo.Schema, Assembly));
        return services;
    }
}
```
Four registrations: the context, the contract implementation (the **only** way other modules can see Teams data), the guard, the migration set.

### Step 10. The Host: health, `/v1/me`, start-up
**File: `src/Host/Endpoints/HealthEndpoint.cs`** (replaces the chapter 1 file)
```csharp
using FastEndpoints;
using Npgsql;

namespace TasksTeams.Host.Endpoints;

public sealed record HealthResponse(string Status, string Version, string Database);

// GET /health: liveness plus a database check. Public, so Docker and load balancers can call it without a token.
public sealed class HealthEndpoint(NpgsqlDataSource dataSource) : EndpointWithoutRequest<HealthResponse>
{
    public override void Configure()
    {
        Get("/health");
        AllowAnonymous();
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        var up = true;
        try
        {
            await using var command = dataSource.CreateCommand("SELECT 1");
            await command.ExecuteScalarAsync(ct);
        }
        catch (Exception) when (!ct.IsCancellationRequested)
        {
            up = false;
        }
        await Send.ResponseAsync(new HealthResponse(up ? "ok" : "degraded", "1.0.0", up ? "up" : "down"),
            up ? StatusCodes.Status200OK : StatusCodes.Status503ServiceUnavailable, ct);
    }
}
```
The health check uses the shared data source, so it tests the same connection settings the modules use. No module is asked: health is a Host concern.

**File: `src/Host/Endpoints/MeEndpoint.cs`**
```csharp
using FastEndpoints;
using TasksTeams.BuildingBlocks.Problems;
using TasksTeams.Identity.Contracts;
using TasksTeams.Teams.Contracts;

namespace TasksTeams.Host.Endpoints;

public sealed record MeTeamDto(Guid TeamId, string Name, string Role);

public sealed record MeDto(
    Guid Id,
    string Username,
    string Email,
    string DisplayName,
    IReadOnlyList<string> Roles,
    IReadOnlyList<string> Scopes,
    IReadOnlyList<MeTeamDto> Teams);

// GET /v1/me: who is calling, with the roles and scopes of the token and the teams the user belongs to.
// It needs facts from two modules, so it lives in the Host: a composition endpoint, built only from contracts.
public sealed class MeEndpoint(ICurrentUser user, IIdentityApi identity, ITeamsApi teams) : EndpointWithoutRequest<MeDto>
{
    public override void Configure()
    {
        Get("/v1/me");
        Policies(AccessPolicies.Read);
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        var profile = await identity.GetProfileAsync(user.Id, ct) ?? throw ProblemException.NotFound("User");
        var memberships = await teams.GetTeamsOfUserAsync(user.Id, ct);
        var roles = user.Roles.Where(role => role is "admin" or "member").Order().ToList();
        await Send.OkAsync(
            new MeDto(user.Id, profile.Username, profile.Email, profile.DisplayName, roles, user.Scopes.Order().ToList(),
                memberships.Select(t => new MeTeamDto(t.TeamId, t.Name, t.Role)).ToList()), ct);
    }
}
```
**API composition:** one HTTP call needs facts that two modules own, so a third party (the Host) calls both contracts and merges the answers. If Identity were later a separate service, this endpoint would call it over HTTP and the code would barely change. It would also be the natural place for a gateway or a "backend for frontend".

**File: `src/Host/Program.cs`** (replaces the chapter 1 file)
```csharp
using System.Text.Json.Serialization;
using FastEndpoints;
using TasksTeams.BuildingBlocks.Data;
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

// Shared services first: the database and the migrator, which must finish before anything else starts.
builder.Services.AddBuildingBlocks(builder.Configuration);

// Each module registers itself with one call. The Host never reaches into a module's internals.
builder.Services.AddIdentityModule(builder.Configuration, builder.Environment)
    .AddTeamsModule()
    .AddTasksModule()
    .AddNotificationsModule();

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
app.UseAuthentication();
app.UseAuthorization();
app.UseFastEndpoints(config =>
{
    config.Errors.StatusCode = StatusCodes.Status422UnprocessableEntity;
    config.Errors.ContentType = "application/problem+json";
    config.Errors.ResponseBuilder = ValidationProblems.Build;
    config.Serializer.Options.UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow;
});

app.Run();
```
New in this file: `AddBuildingBlocks` first (so its hosted service, the migrator, starts first), the Identity module now takes configuration and environment, and the pipeline gets `UseAuthentication` and `UseAuthorization` (order matters: who are you, then may you).

**File: `src/Host/appsettings.json`** (replaces the chapter 1 file)
```json
{
  "Urls": "http://127.0.0.1:8000",
  "ConnectionStrings": {
    "App": "Host=127.0.0.1;Port=5432;Database=tasksteams;Username=tasks_app;Password=tasks_app_local_only;Timeout=5",
    "Migrations": "Host=127.0.0.1;Port=5432;Database=tasksteams;Username=tasks_admin;Password=tasks_admin_local_only;Timeout=5"
  },
  "Database": {
    "RunMigrations": true,
    "Seed": true
  },
  "Auth": {
    "Mode": "Dev"
  },
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft.AspNetCore": "Warning",
      "Microsoft.EntityFrameworkCore": "Warning"
    }
  },
  "AllowedHosts": "localhost;127.0.0.1"
}
```
**Security note:** this file holds two fake local passwords so the example runs. In a real system both connection strings come from environment variables or a secret store (`ConnectionStrings__App`, `ConnectionStrings__Migrations`), and the **admin** string exists only where migrations run (chapter 6 shows the one-off migration job).

**File: `src/Host/Properties/launchSettings.json`**
```json
{
  "profiles": {
    "Host": {
      "commandName": "Project",
      "environmentVariables": {
        "ASPNETCORE_ENVIRONMENT": "Development"
      }
    }
  }
}
```
`dotnet run` reads this file and sets the environment to `Development`, which the stand-in sign-in requires. Docker and published builds ignore the file, so they default to `Production` and the guard refuses the stand-in there.

**File: `requests/new-team.json`**
```json
{"name":"Ops Team","description":"Runs production."}
```

**File: `requests/empty-team.json`**
```json
{"name":""}
```
Two request bodies for `curl`; sending them from a file avoids quoting problems in PowerShell.

### Step 11. Two architecture tests for the data
**File: `tests/ArchitectureTests/DataOwnershipTests.cs`**
```csharp
using System.Reflection;
using System.Text.RegularExpressions;
using TasksTeams.Identity;
using TasksTeams.Notifications;
using TasksTeams.Tasks;
using TasksTeams.Teams;

namespace TasksTeams.ArchitectureTests;

// Data ownership as tests: a module's SQL files may only name the module's own schema. Joins, views, triggers and
// foreign keys across schemas would make two modules one, whatever the C# says.
public sealed partial class DataOwnershipTests
{
    private static readonly Dictionary<string, Assembly> Modules = new()
    {
        ["identity"] = IdentityModule.Assembly,
        ["teams"] = TeamsModule.Assembly,
        ["tasks"] = TasksModule.Assembly,
        ["notifications"] = NotificationsModule.Assembly,
    };

    [Fact]
    public void Migrations_do_not_reference_other_schemas()
    {
        var offences = new List<string>();
        foreach (var (schema, assembly) in Modules)
        {
            foreach (var script in ScriptsOf(assembly))
            {
                foreach (Match match in OtherSchema().Matches(StripComments(script.Text)))
                {
                    if (match.Groups[1].Value != schema)
                    {
                        offences.Add($"{schema}: {script.Name} mentions {match.Value}");
                    }
                }
            }
        }
        Assert.True(offences.Count == 0, string.Join("; ", offences));
    }

    [Fact]
    public void Tables_are_created_in_the_modules_own_schema()
    {
        var offences = new List<string>();
        foreach (var (schema, assembly) in Modules)
        {
            foreach (var script in ScriptsOf(assembly))
            {
                foreach (Match match in CreateTable().Matches(StripComments(script.Text)))
                {
                    if (match.Groups[1].Value != schema)
                    {
                        offences.Add($"{schema}: {script.Name} creates {match.Groups[1].Value}.{match.Groups[2].Value}");
                    }
                }
            }
        }
        Assert.True(offences.Count == 0, string.Join("; ", offences));
    }

    private static IEnumerable<(string Name, string Text)> ScriptsOf(Assembly assembly)
    {
        foreach (var name in assembly.GetManifestResourceNames()
                     .Where(n => n.StartsWith("Migrations.", StringComparison.Ordinal) || n.StartsWith("Seed.", StringComparison.Ordinal)))
        {
            using var reader = new StreamReader(assembly.GetManifestResourceStream(name)!);
            yield return (name, reader.ReadToEnd());
        }
    }

    private static string StripComments(string sql) => LineComment().Replace(sql, "");

    [GeneratedRegex(@"\b(identity|teams|tasks|notifications)\.")]
    private static partial Regex OtherSchema();

    [GeneratedRegex(@"CREATE TABLE (?:IF NOT EXISTS )?(\w+)\.(\w+)", RegexOptions.IgnoreCase)]
    private static partial Regex CreateTable();

    [GeneratedRegex("--.*$", RegexOptions.Multiline)]
    private static partial Regex LineComment();
}
```
The first test reads every embedded SQL file of every module, removes `--` comments, and fails if a file mentions **another module's schema name followed by a dot** (`identity.users` inside the Teams migrations would be caught). The second fails if a module creates a table anywhere but in its own schema. Together with the compiler and the chapter 1 tests, they close the doors on the data side. The tests are text matching: strong enough to catch honest mistakes, not a defence against an adversary (a dynamic SQL string could hide a name). Database privileges (below) are the real lock.

## Run it
Folder: `monolith`. Shell: PowerShell on Windows (on macOS and Linux use `curl` instead of `curl.exe`). Plain `curl` in PowerShell is an alias of another command, so always type `curl.exe` there.

1. Make sure Docker Desktop is running (`docker info` prints a `Server:` section). Create `.env` if you have not (Step 1), then start Postgres and Keycloak. `--wait` returns when both are healthy; Keycloak is the slow one and imports the realm at its first start:
   ```powershell
   Copy-Item .env.example .env
   docker compose -p monolith up -d --wait
   ```
   Expected (typical): lines ending in `Healthy` for `monolith-db-1` and `monolith-keycloak-1`.
2. Run the tests, then start the Host. The Host keeps running and uses this terminal; leave it open:
   ```powershell
   dotnet test
   dotnet run --project src/Host
   ```
   The first `dotnet run` applies the migrations and the demo data; watch the log for `Applied identity Migrations.V001_init.sql` and the same for `teams`.
3. Open a **second** terminal, `cd` into `monolith`, and call the API:
   ```powershell
   curl.exe -s http://127.0.0.1:8000/health
   curl.exe -s http://127.0.0.1:8000/v1/me
   curl.exe -s http://127.0.0.1:8000/v1/teams
   curl.exe -s -H "X-Dev-User: bob" http://127.0.0.1:8000/v1/teams/7ea00000-0000-4000-8000-0000000000aa
   curl.exe -s -i -X POST -H "Content-Type: application/json" -H "Idempotency-Key: 11111111-aaaa-4bbb-8ccc-222222222222" -d "@requests/new-team.json" http://127.0.0.1:8000/v1/teams
   curl.exe -s -i -X POST -H "Content-Type: application/json" -H "Idempotency-Key: 11111111-aaaa-4bbb-8ccc-222222222222" -d "@requests/new-team.json" http://127.0.0.1:8000/v1/teams
   curl.exe -s -i -X POST -H "X-Dev-User: bob" -H "Content-Type: application/json" -d "@requests/new-team.json" http://127.0.0.1:8000/v1/teams
   curl.exe -s -X POST -H "Content-Type: application/json" -d "@requests/empty-team.json" http://127.0.0.1:8000/v1/teams
   ```
4. Look at the database through `psql` inside the `db` container:
   ```powershell
   docker compose -p monolith exec -T db psql -U tasks_admin -d tasksteams -tA -c "SELECT schema_name FROM information_schema.schemata WHERE schema_name IN ('identity','teams','tasks','notifications','migrations') ORDER BY 1"
   docker compose -p monolith exec -T db psql -U tasks_admin -d tasksteams -tA -c "SELECT type, processed_at IS NULL FROM teams.outbox_messages ORDER BY seq"
   docker compose -p monolith exec -T db psql -U tasks_app -d tasksteams -c "SELECT * FROM migrations.history"
   docker compose -p monolith exec -T db psql -U tasks_app -d tasksteams -c "DROP TABLE teams.teams"
   ```
5. Stop the Host with Ctrl+C. Keep the containers for chapter 3, or remove everything (this deletes the data): `docker compose -p monolith down -v --remove-orphans`.

**Predict before you run.** (1) What does the unknown-team request answer, and would it be different for alice? (2) What does the second identical `POST` with the same `Idempotency-Key` return, and how many rows does the outbox table hold after both? (3) What does bob get on `POST /v1/teams`, and which part of the code decides? (4) What does `tasks_app` get for `SELECT * FROM migrations.history`?

Expected output (typical; ids and times vary):
```text
{"status":"ok","version":"1.0.0","database":"up"}
```
`/v1/me` answers a JSON object with `id` `a11ce000-0000-4000-8000-000000000001`, `username` `alice`, `roles` `["admin"]`, the three scopes and `teams` holding "Platform Team" with role `lead` (alice is admin and lead of Platform Team only). `/v1/teams` answers `{"items":[...],"page":{"limit":25,"nextCursor":null}}` with "Mobile Team" first and then "Platform Team" (both were created in one transaction, so they have the same `createdAt` and the larger id comes first), each with `memberCount` and `version` 1.

Expected output (typical), the tail of `dotnet build`, of `dotnet test` and the first `psql` call:
```text
    0 Error(s)
Passed!  - Failed: 0, Passed: <total>, Skipped: 0, Total: <total>
identity
migrations
teams
```

(1) For bob, the unknown id gives a problem with `"status":404`, `"title":"Not found"` and `"detail":"Team was not found."`; for alice (an admin) the same: the team does not exist, so 404 for everybody. (2) The first `POST` prints `HTTP/1.1 201 Created`, `ETag: "1"`, a `Location` header ending `/v1/teams/<id>` and a body with `"name":"Ops Team"` and `"memberCount":1`. The second prints `201` with the **same** id and the extra header `Idempotent-Replayed: true`. The outbox then holds two rows per created team, never four: `audit.entity-changed.v1` twice (one for the team, one for the lead membership), with `t` (true: not delivered yet):
```text
audit.entity-changed.v1|t
audit.entity-changed.v1|t
```
(3) Bob's `POST` answers `HTTP/1.1 403 Forbidden` with a problem body (`"title":"Forbidden"`): the policy `AdminWrite` needs the role `admin` and bob has `member`. (4) The empty-name body answers 422 with `"errors":[{"pointer":"/name",...}]`. The `psql` calls: first the schemas `identity`, `migrations`, `teams`, one per line (`tasks` and `notifications` do not exist yet); then, for `tasks_app`, `ERROR:  permission denied for schema migrations` and `ERROR:  must be owner of table teams`.

## How it works
1. **Start-up order.** `AddBuildingBlocks` registers the migrator as the first hosted service. When the process starts, the migrator connects as `tasks_admin`, takes an advisory lock, creates the `migrations` schema and, for Identity and then Teams, creates the schema and runs the embedded SQL files that are not in `migrations.history` yet. Only then does Kestrel accept requests.
2. **A request.** The pipeline authenticates (the stand-in), authorizes by policy (scope and role), and FastEndpoints calls the endpoint. The endpoint asks `TeamGuard` (object level), does its work through its own `DbContext`, and answers.
3. **A write.** `Publish` adds the event to the same change tracker as the entities; `SaveChangesAsync` writes state and events in one transaction. If anything fails (a duplicate name, a stale version) the transaction rolls back **both**.
4. **Two kinds of cross-module need, two solutions.** A *question* (is this user real? what is this user's name?) becomes a **contract call**. A *consequence* (delete the projects of a deleted team) becomes an **event**. Rule of thumb: ask when you need the answer now to respond to the caller; tell when the other module can act later.
5. **Misconception to drop:** "schema per module is just naming". The proof is `psql`: as `tasks_app` you can read and write rows of your own tables but you cannot touch `migrations`, and you cannot create or drop anything. The privileges are granted per schema in each module's migration, so a module's SQL mistakes cannot damage another module's data by accident.

## Try it
Starter in `exercise/starter`, solution in `exercise/solution`: one new migration of the Teams module.

1. **Guided.** Copy `exercise/starter/src/Teams/Migrations/V002_reserved_team_names.sql` to `src/Teams/Migrations/`. Fill `TODO 1`: a `CHECK` constraint named `teams_name_not_reserved` that refuses the name `admin` (after trimming and lower-casing). Stop the Host with Ctrl+C and start it again (`dotnet run --project src/Host`; the migrator applies the new file once; the log shows `Applied teams Migrations.V002_reserved_team_names.sql`). In `monolith/requests` create the file `admin-team.json` with exactly this one line: `{"name":"Admin"}`. In a second terminal in `monolith` run `curl.exe -s -X POST -H "Content-Type: application/json" -d "@requests/admin-team.json" http://127.0.0.1:8000/v1/teams` (alice is the default dev user). The answer must be 422 with the detail "A value breaks a rule of the database."
2. **Change.** Fill `TODO 2`: an index `teams_created_by_idx` on `teams.teams (created_by)`. Run `dotnet test`: it must still pass. Then, in a scratch copy, add a line `-- ... REFERENCES identity.users` **outside a comment** to the same file and run the tests again: which test fails and with what message? Remove the line.
3. **Stretch (no single answer).** `created_by` and `user_id` can no longer be checked by a foreign key. Describe two ways to keep them honest without letting Teams read the `identity` schema (think: check at write time through the contract, a periodic reconciliation job that asks Identity, an event when a user disappears). What does each cost, and which would you choose for 10 teams? For 10 million?

<details><summary>Solution</summary>

**File: `src/Teams/Migrations/V002_reserved_team_names.sql`**
```sql
-- A team may not be called "admin": the rule lives in the database, so no code path can forget it.
ALTER TABLE teams.teams
    ADD CONSTRAINT teams_name_not_reserved CHECK (lower(btrim(name)) <> 'admin');

-- Which teams did this user create? (a lookup the audit and reporting code will want)
CREATE INDEX teams_created_by_idx ON teams.teams (created_by);
```
A constraint is the strongest place for a rule: it holds for every writer, including a future one. The violation reaches the API as a PostgreSQL `23514` error, which `DbErrors.Map` (chapter 1) turns into 422. For step 2 of "Try it" the test that fails is `Migrations_do_not_reference_other_schemas` with a message of the form `teams: Migrations.V002_reserved_team_names.sql mentions identity.`. For the stretch: a write-time check is simple but needs the other module to be up and can race; reconciliation is robust but delayed; an event is the most decoupled but needs the other module to publish it and a handler here. For 10 teams a write-time check is plenty; at 10 million rows prefer events plus an occasional reconciliation.

</details>

## Check yourself
1. Why does `DELETE /v1/teams/{id}` publish `TeamDeleted` instead of deleting projects itself? <details><summary>Answer</summary>The projects live in the schema of the Tasks module; Teams has no access to it (no reference, no privileges, no foreign key). The event tells the owner to do it.</details>
2. A request with a valid token for bob asks for `GET /v1/teams/<id of Mobile Team>`. Bob is a member. What does he get, and what would carol (lead) and alice (admin, not a member) get? <details><summary>Answer</summary>All three get 200: bob and carol are members, alice is an admin. A user who is neither a member nor admin would get 404.</details>
3. **Find the bug:** an endpoint calls `db.SaveChangesAsync(ct)` first and `db.Publish(...)` after it. What goes wrong? <details><summary>Answer</summary>The event is added to the change tracker after the save, so it is saved only by the next `SaveChangesAsync` (maybe never): the state and the event are no longer in one transaction.</details>
4. Why is the migration history kept in a schema (`migrations`) the runtime role cannot read? <details><summary>Answer</summary>The history is the migrator's business. A compromised application must not be able to edit it (for example to make a migration run again).</details>

## Common mistakes
| Symptom or error text | Cause | Fix |
|---|---|---|
| `Npgsql.PostgresException ... role "tasks_app" does not exist` (typical message) | The data volume was created before `db/init/01-roles.sql` existed, so the init folder did not run | `docker compose -p monolith down -v` and start again (it recreates the volume) |
| `Bind for 127.0.0.1:5432 failed: port is already allocated` (or 8180), or `Failed to bind to address http://127.0.0.1:8000` | Another program or another capstone stack holds the port | Find and stop it ([README, section 3](../../README.md#3-configure)); one stack at a time |
| `dependency failed to start: container monolith-keycloak-1 is unhealthy` (typical message) | Keycloak is slow at its first start or the machine is short of memory | Run `docker compose -p monolith up -d --wait` again; read `docker compose -p monolith logs keycloak` |
| `Auth:Mode=Dev is allowed only in the Development environment.` (the message of our own code) | The Host runs without the launch profile (for example from a published folder or Docker) | Run with `dotnet run --project src/Host`, or set `ASPNETCORE_ENVIRONMENT=Development` |
| `ConnectionStrings:Migrations is required when Database:RunMigrations is true.` (our own message) | The setting is missing (a typo in an environment variable name, `ConnectionStrings__Migrations`) | Add it, or set `Database__RunMigrations=false` where the schema already exists |
| `permission denied for schema teams` (typical message) in the Host log | The migration ran but its `GRANT` lines were skipped, for example because the role was created after the first start | `down -v` and start again |
| `curl` prints `Invoke-WebRequest : ...` or ignores options | PowerShell's `curl` alias | Use `curl.exe` |
| A second run applies nothing and the new migration seems ignored | The file is not an embedded resource (wrong folder, or a name that does not start with `V`/`S`) | The file must be in `Migrations` or `Seed` of the module project; rebuild |
| 201 on the second `POST` but a different `id` | The `Idempotency-Key` differs between the two calls | Send the identical header and body |
| `dotnet test` reports `Migrations_do_not_reference_other_schemas` failed | A SQL file names another module's schema | Move the need into a contract; never join across schemas |

## Best practice
Give each module the smallest possible database privileges and make the structure of the data its owner's decision alone; share facts through contracts, not through tables. Source: EF Core, multiple `DbContext` types with a default schema https://learn.microsoft.com/ef/core/modeling/entity-types#table-schema and PostgreSQL privileges https://www.postgresql.org/docs/17/ddl-priv.html.

## Going further
- Read the [single-project Teams endpoints](../../../backend-dotnet/source/phase-5-hardening/05-hardening/code/src/TasksApi/Features/Teams/CreateTeamEndpoint.cs) next to `CreateTeamEndpoint` above and list every difference.
- [C# 301 background services, outbox and sagas](../../../../tutorials/csharp/301-super-hero-to-legendary/phase-3-resilience-and-messaging/07-background-services-outbox-and-sagas.md) explains the delivery side that chapter 5 builds.
- Open `docker compose -p monolith exec db psql -U tasks_admin -d tasksteams` and run `\dt teams.*` and `\df teams.*` to see the objects the migration created.

## Summary
- You gave each module its own schema, migrations, `DbContext` and database privileges, and read the proof in `psql`.
- You replaced a foreign key, a join and a cascade with a contract call, a batched contract call and an event.
- You wrote the whole Teams module: eight endpoints with ETag, idempotency, merge patch, keyset paging and object-level access.
- You recorded audit and domain events in a transactional outbox, in the same transaction as the data.
- You wrote tests that read SQL files to protect data ownership.

## Next lesson
03. Tasks module: projects, tasks and comments with ETag and If-Match, cursors, filters and problem details, reusing the same contracts.

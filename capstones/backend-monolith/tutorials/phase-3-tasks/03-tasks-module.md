---
track: capstone
level: 301
phase: 3
phase_name: tasks
lesson: 03
title: "Tasks module: ETag, cursors and problem details"
time: 150 min
prerequisites: [capstone-backend-monolith-02]
versions: { dotnet_sdk: "11.0.100", ef_core: "11.0.0", npgsql: "11.0.0", fastendpoints: "9.0.0", postgres: "17" }
verified: 2026-12-07 on Windows 11
source: capstones/backend-monolith/source/phase-3-tasks/03-tasks-module/
assets: []
---

# 03. Tasks module: ETag, cursors and problem details


## What you will be able to do
By the end of this lesson you will be able to:
- **write** a second module (projects, tasks, comments) that uses another module only through `ITeamsApi` and `IIdentityApi`;
- **replace** two stored functions (`complete_task`, `reassign_task`) with module code, a version check and an EF Core concurrency token, and explain what is lost and what is gained;
- **explain** and **demonstrate** strong ETags, `If-Match` (412 and 428), `If-None-Match` (304), JSON Merge Patch, keyset cursors and idempotent creates;
- **predict** which events a task change writes into the outbox, and which it must not.

## Recap
1. In `CreateTeamEndpoint`, why is `Publish` called before `SaveChangesAsync`? <details><summary>Answer</summary>The event is then saved by the same `SaveChangesAsync`, in the same transaction as the data. After the save it would be too late.</details>
2. What replaced the foreign key from `team_members.user_id` to `users`? <details><summary>Answer</summary>A write-time check through `IIdentityApi` (a 404 for an unknown user); there is no database guarantee any more.</details>
3. Who decides "404 or 403" for a team object, and where does that rule live? <details><summary>Answer</summary>`TeamAccessInfo.Decide` in `Teams.Contracts`, used by Teams (`TeamGuard`) and Tasks (`TaskAccess`).</details>

## Why it matters
Two clerks open the same paper form at the same time. Both fix a typo and put it back; the second silently erases the first. The **ETag** is a numbered stamp on the form: "I changed version 3". If the form is already at version 4 the desk says "no, look again" (HTTP 412). The single-project backend let the database enforce this with stored functions. Here the Tasks module cannot ask Teams' tables whether the new assignee belongs to the team, so the rules move into the module's code and a contract call. This chapter shows the trade: more C#, fewer database tricks, and one extra call per assignment that would be a network call in a microservice.

## What you will build
The **Tasks** module: schema `tasks` (projects, tasks, comments, outbox, idempotency), fifteen endpoints (projects: list, create, read, patch, delete; tasks: list with filters, create, read, patch, delete, complete, reassign; comments: list, create, delete), `TaskAccess`, and the events `TaskAssigned` and `TaskCompleted` written to the outbox. At the end, the conformance script should print `14 passed, 4 failed`; the four failures are exactly the things chapters 4 and 5 add (rate-limit headers, real sign-in with 401 and 403, the audit endpoint).

## Before you start
- **Previous work:** chapter 02 finished, so `monolith` builds and `dotnet test` passes. If you skipped it, copy the finished chapter 02 project into `monolith` (PowerShell; replace `<repo>` with your clone of https://github.com/Uee03/Code101, for example `C:\code\Code101`; see the [README, section 2](../../README.md#2-get-the-code)):
  ```powershell
  New-Item -ItemType Directory -Force monolith | Out-Null
  Copy-Item -Recurse -Force "<repo>\capstones\backend-monolith\source\phase-2-teams\02-teams-and-data-ownership\code\*" monolith\
  ```
  macOS and Linux: `mkdir -p monolith && cp -R "<repo>/capstones/backend-monolith/source/phase-2-teams/02-teams-and-data-ownership/code/." monolith/`. Then, in `monolith`, create `.env` (`Copy-Item .env.example .env`; macOS and Linux `cp .env.example .env`).
- **Where you work:** the folder `monolith`. Shell: PowerShell on Windows; macOS and Linux use the same commands with `curl` instead of `curl.exe` and `python3` instead of `python`.
- **Tools** ([README, section 1](../../README.md#1-what-to-install)):

  | Tool | Check | Expected output |
  |------|-------|-----------------|
  | .NET SDK 11.0.100 or newer 11.0.x | `dotnet --version` | a number that starts with `11.0` |
  | Docker Desktop, engine running | `docker info` | a `Server:` section, no `error during connect` |
  | Python 3.10 or newer (for `scripts/call.py` and `scripts/conformance.py`) | `python --version` (macOS and Linux: `python3 --version`) | `Python 3.10` or higher |

- **Ports:** 5432, 8180 and 8000 free apart from your own stack; no other capstone stack running.
- **Time:** about 150 minutes, two sittings: break after Step 4 (projects work), resume at Step 5.
- **Source pack (optional):** every new file is shown in full in this lesson; files that did not change since chapters 01 and 02 are not repeated. The finished code, the exercise starter and the solution are in the repository under `capstones/backend-monolith/source/phase-3-tasks/03-tasks-module/`.
- **Recommended reading, not required:** [Design 301 specification and query object](../../../../tutorials/design/301-super-hero-to-legendary/phase-1-application-patterns/03-specification-and-query-object.md) and [Design 301 CQRS and the mediator](../../../../tutorials/design/301-super-hero-to-legendary/phase-1-application-patterns/04-cqrs-and-the-mediator.md).

New terms (see the [glossary](../../GLOSSARY.md)): **ETag**, **If-Match**, **JSON Merge Patch**, **keyset pagination**, **optimistic concurrency**, **vertical slice**.

## Steps
In `monolith`, create the folders of this chapter (Windows PowerShell; `requests` and `src/BuildingBlocks/Http` already exist from chapter 02):
```powershell
New-Item -ItemType Directory -Force src/Tasks/Data, src/Tasks/Endpoints, src/Tasks/Migrations, src/Tasks/Seed | Out-Null
```
macOS and Linux: `mkdir -p src/Tasks/Data src/Tasks/Endpoints src/Tasks/Migrations src/Tasks/Seed`. Expected: no output. The project file `TasksTeams.Tasks.csproj` from chapter 01 already references the contracts it needs (Teams, Identity, Tasks) and embeds `Migrations` and `Seed`.

### Step 1. The schema of the module
**File: `src/Tasks/Migrations/V001_init.sql`**
```sql
CREATE EXTENSION IF NOT EXISTS pg_trgm;

-- team_id, created_by and assignee_id have no foreign keys: teams and users belong to other modules.
-- projects, tasks and comments keep their foreign keys with cascade: same schema, same owner.
CREATE TABLE tasks.projects (
    id          uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    team_id     uuid        NOT NULL,
    key         text        NOT NULL CHECK (key ~ '^[A-Z][A-Z0-9]{1,9}$'),
    name        text        NOT NULL CHECK (length(btrim(name)) BETWEEN 1 AND 120),
    description text        NOT NULL DEFAULT '' CHECK (length(description) <= 2000),
    archived    boolean     NOT NULL DEFAULT false,
    created_by  uuid        NOT NULL,
    version     integer     NOT NULL DEFAULT 1,
    created_at  timestamptz NOT NULL DEFAULT now(),
    updated_at  timestamptz NOT NULL DEFAULT now(),
    UNIQUE (team_id, key)
);
CREATE INDEX projects_team_created_idx ON tasks.projects (team_id, created_at DESC, id DESC);

CREATE TABLE tasks.tasks (
    id           uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    project_id   uuid        NOT NULL REFERENCES tasks.projects (id) ON DELETE CASCADE,
    title        text        NOT NULL CHECK (length(btrim(title)) BETWEEN 1 AND 200),
    description  text        NOT NULL DEFAULT '' CHECK (length(description) <= 10000),
    status       text        NOT NULL DEFAULT 'todo'
                 CHECK (status IN ('todo', 'in_progress', 'blocked', 'done', 'cancelled')),
    priority     text        NOT NULL DEFAULT 'medium' CHECK (priority IN ('low', 'medium', 'high', 'urgent')),
    assignee_id  uuid,
    due_date     date,
    completed_at timestamptz,
    created_by   uuid        NOT NULL,
    version      integer     NOT NULL DEFAULT 1,
    created_at   timestamptz NOT NULL DEFAULT now(),
    updated_at   timestamptz NOT NULL DEFAULT now(),
    CHECK ((status = 'done') = (completed_at IS NOT NULL))
);
CREATE INDEX tasks_project_created_idx ON tasks.tasks (project_id, created_at DESC, id DESC);
CREATE INDEX tasks_project_status_idx ON tasks.tasks (project_id, status);
CREATE INDEX tasks_project_due_idx ON tasks.tasks (project_id, due_date, id) WHERE due_date IS NOT NULL;
CREATE INDEX tasks_assignee_idx ON tasks.tasks (assignee_id) WHERE assignee_id IS NOT NULL;
CREATE INDEX tasks_title_trgm_idx ON tasks.tasks USING gin (title gin_trgm_ops);

CREATE TABLE tasks.comments (
    id         uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    task_id    uuid        NOT NULL REFERENCES tasks.tasks (id) ON DELETE CASCADE,
    author_id  uuid        NOT NULL,
    body       text        NOT NULL CHECK (length(btrim(body)) BETWEEN 1 AND 2000),
    created_at timestamptz NOT NULL DEFAULT now()
);
CREATE INDEX comments_task_created_idx ON tasks.comments (task_id, created_at, id);

CREATE TABLE tasks.outbox_messages (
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
CREATE INDEX outbox_pending_idx ON tasks.outbox_messages (seq) WHERE processed_at IS NULL AND dead_at IS NULL;

CREATE TABLE tasks.idempotency_keys (
    user_id       uuid        NOT NULL,
    key           text        NOT NULL CHECK (length(key) BETWEEN 8 AND 128),
    request_hash  text        NOT NULL,
    status_code   integer,
    response_body jsonb,
    created_at    timestamptz NOT NULL DEFAULT now(),
    expires_at    timestamptz NOT NULL DEFAULT now() + interval '24 hours',
    PRIMARY KEY (user_id, key)
);
CREATE INDEX idempotency_expires_idx ON tasks.idempotency_keys (expires_at);

-- Bumps `version` only when a column really changed, so a no-op PATCH keeps the same ETag.
CREATE FUNCTION tasks.bump_version() RETURNS trigger LANGUAGE plpgsql AS $$
BEGIN
    IF NEW IS DISTINCT FROM OLD THEN
        NEW.version := OLD.version + 1;
    END IF;
    RETURN NEW;
END
$$;

CREATE FUNCTION tasks.set_updated_at() RETURNS trigger LANGUAGE plpgsql AS $$
BEGIN
    IF NEW IS DISTINCT FROM OLD THEN
        NEW.updated_at := now();
    END IF;
    RETURN NEW;
END
$$;

-- Keeps completed_at in step with status, so the CHECK on tasks always holds.
CREATE FUNCTION tasks.sync_completed_at() RETURNS trigger LANGUAGE plpgsql AS $$
BEGIN
    IF NEW.status = 'done' THEN
        IF TG_OP = 'UPDATE' AND OLD.status = 'done' THEN
            NEW.completed_at := OLD.completed_at;
        ELSE
            NEW.completed_at := now();
        END IF;
    ELSE
        NEW.completed_at := NULL;
    END IF;
    RETURN NEW;
END
$$;

-- BEFORE triggers of one event fire in name order: bump_version, set_updated_at, sync_completed_at.
CREATE TRIGGER trg_bump_version BEFORE UPDATE ON tasks.projects FOR EACH ROW EXECUTE FUNCTION tasks.bump_version();
CREATE TRIGGER trg_bump_version BEFORE UPDATE ON tasks.tasks FOR EACH ROW EXECUTE FUNCTION tasks.bump_version();
CREATE TRIGGER trg_set_updated_at BEFORE UPDATE ON tasks.projects FOR EACH ROW EXECUTE FUNCTION tasks.set_updated_at();
CREATE TRIGGER trg_set_updated_at BEFORE UPDATE ON tasks.tasks FOR EACH ROW EXECUTE FUNCTION tasks.set_updated_at();
CREATE TRIGGER trg_sync_completed_at BEFORE INSERT OR UPDATE ON tasks.tasks
    FOR EACH ROW EXECUTE FUNCTION tasks.sync_completed_at();

GRANT USAGE ON SCHEMA tasks TO tasks_app;
GRANT SELECT, INSERT, UPDATE, DELETE ON tasks.projects, tasks.tasks, tasks.comments, tasks.outbox_messages, tasks.idempotency_keys
    TO tasks_app;
```
Everything is the platform's `projects`, `tasks` and `comments`, with three differences: the foreign keys to `teams` and `users` are gone (plain `uuid` columns); the audit trigger is gone (events replace it); and the helper functions are this schema's own copies. The `CHECK ((status = 'done') = (completed_at IS NOT NULL))` plus the `sync_completed_at` trigger mean no code path can produce a done task without a completion time. `pg_trgm` and the `gin_trgm_ops` index make `title ILIKE '%text%'` searches fast.

**File: `src/Tasks/Seed/S001_demo_work.sql`**
```sql
-- Demo projects, tasks and comments. The team and user ids are those of the Teams and Identity seeds (and of the Keycloak realm).
-- Nothing checks them: this schema holds plain ids, and the modules agree on them through the contracts.
INSERT INTO tasks.projects (id, team_id, key, name, description, created_by) VALUES
    ('9a000000-0000-4000-8000-000000000001', '7ea00000-0000-4000-8000-000000000001', 'PLAT', 'Platform Launch', 'Get the first release out.', 'a11ce000-0000-4000-8000-000000000001'),
    ('9a000000-0000-4000-8000-000000000002', '7ea00000-0000-4000-8000-000000000001', 'DOCS', 'Documentation', 'Guides and API reference.', 'a11ce000-0000-4000-8000-000000000001'),
    ('9a000000-0000-4000-8000-000000000003', '7ea00000-0000-4000-8000-000000000002', 'MOB', 'Mobile App', 'The Flutter client.', 'ca401000-0000-4000-8000-000000000003')
ON CONFLICT DO NOTHING;

INSERT INTO tasks.tasks (id, project_id, title, description, status, priority, assignee_id, due_date, created_by) VALUES
    ('7a500000-0000-4000-8000-000000000001', '9a000000-0000-4000-8000-000000000001', 'Write the OpenAPI contract', 'Every endpoint and schema.', 'done', 'high', 'a11ce000-0000-4000-8000-000000000001', '2027-01-15', 'a11ce000-0000-4000-8000-000000000001'),
    ('7a500000-0000-4000-8000-000000000002', '9a000000-0000-4000-8000-000000000001', 'Design the database', 'Tables, indexes, stored procedures.', 'done', 'high', 'b0b00000-0000-4000-8000-000000000002', '2027-01-22', 'a11ce000-0000-4000-8000-000000000001'),
    ('7a500000-0000-4000-8000-000000000003', '9a000000-0000-4000-8000-000000000001', 'Configure Keycloak', 'Realm, clients, roles and users.', 'in_progress', 'urgent', 'ca401000-0000-4000-8000-000000000003', '2027-02-05', 'a11ce000-0000-4000-8000-000000000001'),
    ('7a500000-0000-4000-8000-000000000004', '9a000000-0000-4000-8000-000000000001', 'Run the conformance script', 'All checks green on every backend.', 'todo', 'medium', NULL, '2027-02-19', 'b0b00000-0000-4000-8000-000000000002'),
    ('7a500000-0000-4000-8000-000000000005', '9a000000-0000-4000-8000-000000000001', 'Add rate limiting', 'RateLimit headers and 429 responses.', 'blocked', 'medium', 'b0b00000-0000-4000-8000-000000000002', NULL, 'a11ce000-0000-4000-8000-000000000001'),
    ('7a500000-0000-4000-8000-000000000006', '9a000000-0000-4000-8000-000000000002', 'Write the getting started guide', 'From clone to first request.', 'todo', 'low', 'ca401000-0000-4000-8000-000000000003', '2027-03-01', 'a11ce000-0000-4000-8000-000000000001'),
    ('7a500000-0000-4000-8000-000000000007', '9a000000-0000-4000-8000-000000000003', 'Sign in with PKCE', 'Authorization code flow on a phone.', 'in_progress', 'high', 'ca401000-0000-4000-8000-000000000003', '2027-02-12', 'ca401000-0000-4000-8000-000000000003'),
    ('7a500000-0000-4000-8000-000000000008', '9a000000-0000-4000-8000-000000000003', 'Cache tasks offline', 'Show the last list without a network.', 'todo', 'medium', 'b0b00000-0000-4000-8000-000000000002', NULL, 'ca401000-0000-4000-8000-000000000003')
ON CONFLICT DO NOTHING;

INSERT INTO tasks.comments (id, task_id, author_id, body) VALUES
    ('c0000000-0000-4000-8000-000000000001', '7a500000-0000-4000-8000-000000000003', 'a11ce000-0000-4000-8000-000000000001', 'Remember to turn on brute-force protection.'),
    ('c0000000-0000-4000-8000-000000000002', '7a500000-0000-4000-8000-000000000003', 'ca401000-0000-4000-8000-000000000003', 'Done in the realm file, checking the token lifetimes next.'),
    ('c0000000-0000-4000-8000-000000000003', '7a500000-0000-4000-8000-000000000007', 'b0b00000-0000-4000-8000-000000000002', 'The emulator needs adb reverse for port 8180.')
ON CONFLICT DO NOTHING;
```
The data of the platform seed, minus the 21 audit rows it wrote (the audit trail is the Notifications module's business and starts empty).

### Step 2. Entities, context, access and events
**File: `src/Tasks/Data/Entities.cs`**
```csharp
using TasksTeams.BuildingBlocks.Data;

namespace TasksTeams.Tasks.Data;

// Plain classes that mirror the tables of the schema "tasks" (V001_init.sql). Nobody outside this module can see them.

internal sealed class Project : ICreated
{
    public Guid Id { get; set; }
    public Guid TeamId { get; set; }
    public string Key { get; set; } = "";
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    public bool Archived { get; set; }
    public Guid CreatedBy { get; set; }
    public int Version { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}

// Named TaskItem so it never clashes with System.Threading.Tasks.Task.
internal sealed class TaskItem : ICreated
{
    public Guid Id { get; set; }
    public Guid ProjectId { get; set; }
    public string Title { get; set; } = "";
    public string Description { get; set; } = "";
    public string Status { get; set; } = "todo";
    public string Priority { get; set; } = "medium";
    public Guid? AssigneeId { get; set; }
    public DateOnly? DueDate { get; set; }
    public DateTimeOffset? CompletedAt { get; set; }
    public Guid CreatedBy { get; set; }
    public int Version { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public Project? Project { get; set; }
}

internal sealed class Comment : ICreated
{
    public Guid Id { get; set; }
    public Guid TaskId { get; set; }
    public Guid AuthorId { get; set; }
    public string Body { get; set; } = "";
    public DateTimeOffset CreatedAt { get; set; }
    public TaskItem? TaskItem { get; set; }
}
```
`Project.TeamId` is just a `Guid`, with no `Team` property: the module holds a reference by id, not by object.

**File: `src/Tasks/Data/TasksDbContext.cs`**
```csharp
using Microsoft.EntityFrameworkCore;
using TasksTeams.BuildingBlocks.Data;
using TasksTeams.BuildingBlocks.Messaging;

namespace TasksTeams.Tasks.Data;

internal sealed class TasksDbContext(DbContextOptions<TasksDbContext> options) : DbContext(options)
{
    public DbSet<Project> Projects => Set<Project>();
    public DbSet<TaskItem> Tasks => Set<TaskItem>();
    public DbSet<Comment> Comments => Set<Comment>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        // Every table of this context lives in the schema "tasks". No other module's context may name it.
        model.HasDefaultSchema(ModuleInfo.Schema);
        model.Entity<Project>().ToTable("projects");
        model.Entity<TaskItem>().ToTable("tasks");
        model.Entity<TaskItem>().HasOne(t => t.Project).WithMany().HasForeignKey(t => t.ProjectId);
        model.Entity<Comment>().ToTable("comments");
        model.Entity<Comment>().HasOne(c => c.TaskItem).WithMany().HasForeignKey(c => c.TaskId);
        model.UseVersioned<Project>();
        model.UseVersioned<TaskItem>();
        model.Entity<TaskItem>().Property(t => t.CompletedAt).ValueGeneratedOnAddOrUpdate();
        model.Entity<Comment>().Property(c => c.CreatedAt).ValueGeneratedOnAdd();
        model.MapOutbox();
        model.MapIdempotency();
        model.UseSnakeCaseColumns();
    }
}
```
`UseVersioned<Project>()` and `UseVersioned<TaskItem>()` give both entities the version concurrency token. `CompletedAt` is generated by the trigger, so EF reads it back after an update.

**File: `src/Tasks/Data/TaskAccess.cs`**
```csharp
using Microsoft.EntityFrameworkCore;
using TasksTeams.BuildingBlocks.Problems;
using TasksTeams.Identity.Contracts;
using TasksTeams.Teams.Contracts;

namespace TasksTeams.Tasks.Data;

// Object-level authorization for projects, tasks and comments. The team belongs to another module, so the facts
// (does it exist, what is this user's role) come from the Teams contract, and the decision from the shared rule Decide.
internal sealed class TaskAccess(TasksDbContext db, ITeamsApi teams, ICurrentUser user)
{
    public async Task RequireTeamAsync(Guid teamId, TeamLevel level, CancellationToken ct, string what = "Team")
    {
        var access = await teams.GetAccessAsync(teamId, user.Id, ct);
        switch (access.Decide(user.IsAdmin, level))
        {
            case AccessDecision.NotFound:
                throw ProblemException.NotFound(what);
            case AccessDecision.Forbidden:
                throw ProblemException.Forbidden("Only a team lead or an admin can do this.");
        }
    }

    public async Task<Guid> RequireProjectAsync(Guid projectId, TeamLevel level, CancellationToken ct)
    {
        var teamId = await db.Projects.Where(p => p.Id == projectId).Select(p => (Guid?)p.TeamId).SingleOrDefaultAsync(ct)
                     ?? throw ProblemException.NotFound("Project");
        await RequireTeamAsync(teamId, level, ct, "Project");
        return teamId;
    }

    public async Task<Guid> RequireTaskAsync(Guid taskId, TeamLevel level, CancellationToken ct)
    {
        var teamId = await db.Tasks.Where(t => t.Id == taskId).Select(t => (Guid?)t.Project!.TeamId).SingleOrDefaultAsync(ct)
                     ?? throw ProblemException.NotFound("Task");
        await RequireTeamAsync(teamId, level, ct, "Task");
        return teamId;
    }

    // A task may only be given to someone who belongs to the project's team. The platform did this in the stored function
    // reassign_task with a join; here the Teams module answers.
    public async Task EnsureAssigneeAsync(Guid teamId, Guid? assigneeId, CancellationToken ct)
    {
        if (assigneeId is { } id && (await teams.GetAccessAsync(teamId, id, ct)).Role is null)
        {
            throw ProblemException.Unprocessable("The assignee is not a member of the project's team.");
        }
    }
}
```
Every endpoint starts here. Two steps: find the team id from **our own** tables (project, or task through its project), then ask the Teams contract about that team and this user. A task of a deleted team gives `Exists = false`, so `Decide` returns `NotFound`, and a stranger never learns that the id exists. **Count the contract calls:** most requests make exactly one `GetAccessAsync`; assigning a task makes two (the caller and the assignee). These numbers are what you would measure if you ever extracted Teams.

**File: `src/Tasks/Data/TaskEvents.cs`**
```csharp
using TasksTeams.BuildingBlocks.Messaging;
using TasksTeams.SharedKernel;
using TasksTeams.Tasks.Contracts;

namespace TasksTeams.Tasks.Data;

// The one place that decides which events a task change produces: the audit event always, and the domain events
// TaskAssigned and TaskCompleted when the assignee or the status really changed. Call it before SaveChangesAsync.
internal static class TaskEvents
{
    public static void PublishCreated(TasksDbContext db, TaskItem task, Guid teamId, Guid actorId)
    {
        db.Publish(EntityChanged.Create("task", task.Id, AuditActions.Create, actorId,
            new { title = task.Title, projectId = task.ProjectId }));
        if (task.AssigneeId is { } assignee)
        {
            db.Publish(new TaskAssigned(task.Id, task.Title, task.ProjectId, teamId, assignee, null, actorId));
        }
    }

    public static void PublishChanged(TasksDbContext db, TaskItem task, Guid teamId, Guid actorId, string previousStatus,
        Guid? previousAssignee, IDictionary<string, object?> changes)
    {
        db.Publish(EntityChanged.Create("task", task.Id, AuditActions.Update, actorId, changes));
        if (task.AssigneeId is { } assignee && task.AssigneeId != previousAssignee)
        {
            db.Publish(new TaskAssigned(task.Id, task.Title, task.ProjectId, teamId, assignee, previousAssignee, actorId));
        }
        if (task.Status == "done" && previousStatus != "done")
        {
            db.Publish(new TaskCompleted(task.Id, task.Title, task.ProjectId, teamId, actorId, task.CreatedBy, task.AssigneeId));
        }
    }
}
```
Four endpoints change tasks (create, patch, complete, reassign). If each decided on its own when to publish `TaskAssigned`, they would drift. One class decides: an assignment event only when the assignee **really changed** to a person, a completion event only on the step into `done`. Events carry what a consumer needs (title, ids) so the consumer never calls back.

### Step 3. DTOs, requests and rules
**File: `src/Tasks/Endpoints/Dtos.cs`**
```csharp
using System.Linq.Expressions;
using TasksTeams.Identity.Contracts;
using TasksTeams.Tasks.Data;

namespace TasksTeams.Tasks.Endpoints;

internal sealed record ProjectDto(
    Guid Id,
    Guid TeamId,
    string Key,
    string Name,
    string Description,
    bool Archived,
    int Version,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);

internal sealed record TaskDto(
    Guid Id,
    Guid ProjectId,
    string Title,
    string Description,
    string Status,
    string Priority,
    Guid? AssigneeId,
    DateOnly? DueDate,
    DateTimeOffset? CompletedAt,
    Guid CreatedBy,
    int Version,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);

internal sealed record CommentDto(Guid Id, Guid TaskId, UserSummary Author, string Body, DateTimeOffset CreatedAt);

// A comment row before the author's name is added from the Identity module.
internal sealed record CommentRow(Guid Id, Guid TaskId, Guid AuthorId, string Body, DateTimeOffset CreatedAt);

// Requests that carry only an id from the route, or the route id plus the paging query parameters.
internal sealed class ProjectIdRequest
{
    public Guid ProjectId { get; set; }
}

internal sealed class TaskIdRequest
{
    public Guid TaskId { get; set; }
}

internal sealed class CommentIdRequest
{
    public Guid CommentId { get; set; }
}

internal sealed class CommentPageRequest
{
    public Guid TaskId { get; set; }
    public int? Limit { get; set; }
    public string? Cursor { get; set; }
}

// The allowed values; they match the CHECK constraints on the tasks table.
internal static class TaskRules
{
    public static readonly string[] Statuses = ["todo", "in_progress", "blocked", "done", "cancelled"];
    public static readonly string[] Priorities = ["low", "medium", "high", "urgent"];

    public static bool IsTitle(string? title) => title is not null && title.Trim().Length is >= 1 and <= 200;

    public static bool IsDescription(string? text) => text is not null && text.Length <= 10000;
}

// Entity to DTO mappings written as expression trees, so EF Core turns them into a SELECT of just those columns.
internal static class TaskProjections
{
    public static readonly Expression<Func<Project, ProjectDto>> ToProject = p =>
        new ProjectDto(p.Id, p.TeamId, p.Key, p.Name, p.Description, p.Archived, p.Version, p.CreatedAt, p.UpdatedAt);

    public static readonly Expression<Func<TaskItem, TaskDto>> ToTask = t =>
        new TaskDto(t.Id, t.ProjectId, t.Title, t.Description, t.Status, t.Priority, t.AssigneeId, t.DueDate,
            t.CompletedAt, t.CreatedBy, t.Version, t.CreatedAt, t.UpdatedAt);

    public static readonly Expression<Func<Comment, CommentRow>> ToCommentRow = c =>
        new CommentRow(c.Id, c.TaskId, c.AuthorId, c.Body, c.CreatedAt);
}
```
`CommentDto` carries the author as a `UserSummary`, a type of the **Identity contract**: Tasks reuses the published type instead of copying it.

### Step 4. Project endpoints
**File: `src/Tasks/Endpoints/CreateProjectEndpoint.cs`**
```csharp
using System.Text.RegularExpressions;
using FastEndpoints;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using TasksTeams.BuildingBlocks.Data;
using TasksTeams.BuildingBlocks.Http;
using TasksTeams.BuildingBlocks.Messaging;
using TasksTeams.Identity.Contracts;
using TasksTeams.SharedKernel;
using TasksTeams.Tasks.Data;
using TasksTeams.Teams.Contracts;

namespace TasksTeams.Tasks.Endpoints;

internal sealed class CreateProjectRequest
{
    public Guid TeamId { get; set; }

    public string Key { get; set; } = "";
    public string Name { get; set; } = "";
    public string? Description { get; set; }

    [FromHeader("Idempotency-Key", IsRequired = false)]
    public string? IdempotencyKey { get; set; }
}

internal sealed partial class CreateProjectValidator : Validator<CreateProjectRequest>
{
    public CreateProjectValidator()
    {
        RuleFor(x => x.Key).Matches(KeyPattern()).WithMessage("must be 2 to 10 characters: A to Z first, then A to Z or 0 to 9");
        RuleFor(x => x.Name).Must(name => name.Trim().Length is >= 1 and <= 120).WithMessage("must be between 1 and 120 characters");
        RuleFor(x => x.Description).MaximumLength(2000).WithMessage("must be at most 2000 characters");
    }

    [GeneratedRegex("^[A-Z][A-Z0-9]{1,9}$")]
    private static partial Regex KeyPattern();
}

// POST /v1/teams/{teamId}/projects (lead or admin): a duplicate key in the team is a 409 from the unique constraint.
// The team belongs to another module; TaskAccess asks the Teams contract whether it exists and what the caller may do.
internal sealed class CreateProjectEndpoint(TasksDbContext db, ICurrentUser user, TaskAccess access)
    : Endpoint<CreateProjectRequest, ProjectDto>
{
    public override void Configure()
    {
        Post("/v1/teams/{teamId}/projects");
        Policies(AccessPolicies.Write);
    }

    public override async Task HandleAsync(CreateProjectRequest req, CancellationToken ct)
    {
        await access.RequireTeamAsync(req.TeamId, TeamLevel.Lead, ct);
        var (project, replayed) = await TasksTeams.BuildingBlocks.Data.Idempotency.RunAsync(db, user.Id, HttpContext, req.IdempotencyKey, req, async () =>
        {
            var entity = new Project
            {
                TeamId = req.TeamId,
                Key = req.Key,
                Name = req.Name.Trim(),
                Description = req.Description ?? "",
                CreatedBy = user.Id,
            };
            db.Projects.Add(entity);
            db.Publish(EntityChanged.Create("project", entity.Id, AuditActions.Create, user.Id,
                new { teamId = entity.TeamId, key = entity.Key, name = entity.Name }));
            await db.SaveChangesAsync(ct);
            return await db.Projects.AsNoTracking().Where(p => p.Id == entity.Id).Select(TaskProjections.ToProject).SingleAsync(ct);
        }, ct);
        ResponseHeaders.Created(HttpContext, $"/v1/projects/{project.Id}", project.Version, replayed);
        await Send.ResponseAsync(project, StatusCodes.Status201Created, ct);
    }
}
```
The team check comes first, through the contract: a non-existent team gives 404 here too, which a foreign key would have given as a database error.

**File: `src/Tasks/Endpoints/GetProjectEndpoint.cs`**
```csharp
using FastEndpoints;
using Microsoft.EntityFrameworkCore;
using TasksTeams.BuildingBlocks.Http;
using TasksTeams.Identity.Contracts;
using TasksTeams.Tasks.Data;
using TasksTeams.Teams.Contracts;

namespace TasksTeams.Tasks.Endpoints;

// GET /v1/projects/{projectId}: a project of one of the caller's teams, with its ETag.
internal sealed class GetProjectEndpoint(TasksDbContext db, TaskAccess access) : Endpoint<ProjectIdRequest, ProjectDto>
{
    public override void Configure()
    {
        Get("/v1/projects/{projectId}");
        Policies(AccessPolicies.Read);
    }

    public override async Task HandleAsync(ProjectIdRequest req, CancellationToken ct)
    {
        await access.RequireProjectAsync(req.ProjectId, TeamLevel.Member, ct);
        var project = await db.Projects.AsNoTracking().Where(p => p.Id == req.ProjectId).Select(TaskProjections.ToProject).SingleAsync(ct);
        ETags.Set(HttpContext, project.Version);
        await Send.OkAsync(project, ct);
    }
}
```

**File: `src/Tasks/Endpoints/ListProjectsEndpoint.cs`**
```csharp
using FastEndpoints;
using Microsoft.EntityFrameworkCore;
using TasksTeams.BuildingBlocks.Data;
using TasksTeams.BuildingBlocks.Http;
using TasksTeams.Identity.Contracts;
using TasksTeams.Tasks.Data;
using TasksTeams.Teams.Contracts;

namespace TasksTeams.Tasks.Endpoints;

internal sealed class ListProjectsRequest
{
    public Guid TeamId { get; set; }
    public bool Archived { get; set; }
    public string? Sort { get; set; }
    public int? Limit { get; set; }
    public string? Cursor { get; set; }
}

// GET /v1/teams/{teamId}/projects: archived projects are hidden unless archived=true.
internal sealed class ListProjectsEndpoint(TasksDbContext db, TaskAccess access)
    : Endpoint<ListProjectsRequest, Paged<ProjectDto>>
{
    public override void Configure()
    {
        Get("/v1/teams/{teamId}/projects");
        Policies(AccessPolicies.Read);
    }

    public override async Task HandleAsync(ListProjectsRequest req, CancellationToken ct)
    {
        var limit = Paging.CheckLimit(req.Limit);
        var descending = Paging.CheckSort(req.Sort) == "-createdAt";
        await access.RequireTeamAsync(req.TeamId, TeamLevel.Member, ct);
        var ordered = db.Projects.AsNoTracking()
            .Where(p => p.TeamId == req.TeamId && p.Archived == req.Archived)
            .AfterCreatedCursor(req.Cursor, descending)
            .OrderByCreated(descending);
        var page = await Paging.ToPageAsync(ordered.Select(TaskProjections.ToProject), limit,
            p => Paging.CreatedCursor(p.CreatedAt, p.Id), ct);
        await Send.OkAsync(page, ct);
    }
}
```

**File: `src/Tasks/Endpoints/UpdateProjectEndpoint.cs`**
```csharp
using FastEndpoints;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using TasksTeams.BuildingBlocks.Data;
using TasksTeams.BuildingBlocks.Http;
using TasksTeams.BuildingBlocks.Messaging;
using TasksTeams.Identity.Contracts;
using TasksTeams.SharedKernel;
using TasksTeams.Tasks.Data;
using TasksTeams.Teams.Contracts;

namespace TasksTeams.Tasks.Endpoints;

internal sealed class UpdateProjectRequest
{
    public Guid ProjectId { get; set; }

    [FromHeader("If-Match", IsRequired = false)]
    public string? IfMatch { get; set; }

    public Optional<string> Name { get; set; }
    public Optional<string> Description { get; set; }
    public Optional<bool?> Archived { get; set; }
}

internal sealed class UpdateProjectValidator : Validator<UpdateProjectRequest>
{
    public UpdateProjectValidator()
    {
        RuleFor(x => x).Must(x => x.Name.IsSet || x.Description.IsSet || x.Archived.IsSet)
            .WithMessage("send at least one of name, description and archived");
        When(x => x.Name.IsSet, () => RuleFor(x => x.Name.Value)
            .Must(name => name is not null && name.Trim().Length is >= 1 and <= 120)
            .OverridePropertyName("Name").WithMessage("must be between 1 and 120 characters"));
        When(x => x.Description.IsSet, () => RuleFor(x => x.Description.Value)
            .Must(text => text is not null && text.Length <= 2000)
            .OverridePropertyName("Description").WithMessage("must be at most 2000 characters"));
        When(x => x.Archived.IsSet, () => RuleFor(x => x.Archived.Value)
            .NotNull().OverridePropertyName("Archived").WithMessage("must be true or false"));
    }
}

// PATCH /v1/projects/{projectId} (lead or admin): rename, describe, archive or restore; guarded by If-Match.
internal sealed class UpdateProjectEndpoint(TasksDbContext db, ICurrentUser user, TaskAccess access)
    : Endpoint<UpdateProjectRequest, ProjectDto>
{
    public override void Configure()
    {
        Patch("/v1/projects/{projectId}");
        Policies(AccessPolicies.Write);
    }

    public override async Task HandleAsync(UpdateProjectRequest req, CancellationToken ct)
    {
        await access.RequireProjectAsync(req.ProjectId, TeamLevel.Lead, ct);
        var expected = ETags.RequireIfMatch(req.IfMatch);
        var project = await db.Projects.SingleAsync(p => p.Id == req.ProjectId, ct);
        ETags.EnsureCurrent(project.Version, expected, "project");
        var changes = new Dictionary<string, object?>();
        if (req.Name.IsSet)
        {
            project.Name = req.Name.Value!.Trim();
            changes["name"] = project.Name;
        }
        if (req.Description.IsSet)
        {
            project.Description = req.Description.Value!;
            changes["description"] = project.Description;
        }
        if (req.Archived.IsSet)
        {
            project.Archived = req.Archived.Value!.Value;
            changes["archived"] = project.Archived;
        }
        if (db.HasChanges(project))
        {
            db.Publish(EntityChanged.Create("project", project.Id, AuditActions.Update, user.Id, changes));
        }
        await db.SaveChangesAsync(ct);
        var updated = await db.Projects.AsNoTracking().Where(p => p.Id == req.ProjectId).Select(TaskProjections.ToProject).SingleAsync(ct);
        ETags.Set(HttpContext, updated.Version);
        await Send.OkAsync(updated, ct);
    }
}
```
**JSON Merge Patch** (RFC 7396) is the PATCH style where a field that is present changes, a field that is absent stays, and `null` clears. `Optional<T>` (chapter 2) carries the "present or absent" bit through the JSON reader.

**File: `src/Tasks/Endpoints/DeleteProjectEndpoint.cs`**
```csharp
using FastEndpoints;
using Microsoft.EntityFrameworkCore;
using TasksTeams.BuildingBlocks.Messaging;
using TasksTeams.Identity.Contracts;
using TasksTeams.SharedKernel;
using TasksTeams.Tasks.Data;
using TasksTeams.Teams.Contracts;

namespace TasksTeams.Tasks.Endpoints;

// DELETE /v1/projects/{projectId} (lead or admin): the database cascades to the project's tasks and comments (same schema).
internal sealed class DeleteProjectEndpoint(TasksDbContext db, ICurrentUser user, TaskAccess access) : Endpoint<ProjectIdRequest>
{
    public override void Configure()
    {
        Delete("/v1/projects/{projectId}");
        Policies(AccessPolicies.Write);
    }

    public override async Task HandleAsync(ProjectIdRequest req, CancellationToken ct)
    {
        await access.RequireProjectAsync(req.ProjectId, TeamLevel.Lead, ct);
        var project = await db.Projects.SingleAsync(p => p.Id == req.ProjectId, ct);
        db.Projects.Remove(project);
        db.Publish(EntityChanged.Create("project", project.Id, AuditActions.Delete, user.Id,
            new { teamId = project.TeamId, key = project.Key, name = project.Name }));
        await db.SaveChangesAsync(ct);
        await Send.NoContentAsync(ct);
    }
}
```
Only the project's own delete is audited: the tasks and comments removed by the database cascade are not (the platform's trigger would have logged each one). That is a known, honest loss; the exercise ideas at the end of chapter 5 mention it.

### Step 5. Task endpoints
**File: `src/Tasks/Endpoints/CreateTaskEndpoint.cs`**
```csharp
using FastEndpoints;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using TasksTeams.BuildingBlocks.Data;
using TasksTeams.BuildingBlocks.Http;
using TasksTeams.BuildingBlocks.Problems;
using TasksTeams.Identity.Contracts;
using TasksTeams.Tasks.Data;
using TasksTeams.Teams.Contracts;

namespace TasksTeams.Tasks.Endpoints;

internal sealed class CreateTaskRequest
{
    public Guid ProjectId { get; set; }

    public string Title { get; set; } = "";
    public string? Description { get; set; }
    public string? Priority { get; set; }
    public Guid? AssigneeId { get; set; }
    public DateOnly? DueDate { get; set; }

    [FromHeader("Idempotency-Key", IsRequired = false)]
    public string? IdempotencyKey { get; set; }
}

internal sealed class CreateTaskValidator : Validator<CreateTaskRequest>
{
    public CreateTaskValidator()
    {
        RuleFor(x => x.Title).Must(TaskRules.IsTitle).WithMessage("must be between 1 and 200 characters");
        RuleFor(x => x.Description).Must(text => text is null || TaskRules.IsDescription(text))
            .WithMessage("must be at most 10000 characters");
        RuleFor(x => x.Priority).Must(p => p is null || TaskRules.Priorities.Contains(p))
            .WithMessage("must be low, medium, high or urgent");
    }
}

// POST /v1/projects/{projectId}/tasks (any member): an archived project accepts no new tasks.
internal sealed class CreateTaskEndpoint(TasksDbContext db, ICurrentUser user, TaskAccess access)
    : Endpoint<CreateTaskRequest, TaskDto>
{
    public override void Configure()
    {
        Post("/v1/projects/{projectId}/tasks");
        Policies(AccessPolicies.Write);
    }

    public override async Task HandleAsync(CreateTaskRequest req, CancellationToken ct)
    {
        var teamId = await access.RequireProjectAsync(req.ProjectId, TeamLevel.Member, ct);
        if (await db.Projects.AnyAsync(p => p.Id == req.ProjectId && p.Archived, ct))
        {
            throw ProblemException.Conflict("The project is archived.", "project_archived");
        }
        await access.EnsureAssigneeAsync(teamId, req.AssigneeId, ct);
        var (task, replayed) = await TasksTeams.BuildingBlocks.Data.Idempotency.RunAsync(db, user.Id, HttpContext, req.IdempotencyKey, req, async () =>
        {
            var entity = new TaskItem
            {
                ProjectId = req.ProjectId,
                Title = req.Title.Trim(),
                Description = req.Description ?? "",
                Priority = req.Priority ?? "medium",
                AssigneeId = req.AssigneeId,
                DueDate = req.DueDate,
                CreatedBy = user.Id,
            };
            db.Tasks.Add(entity);
            TaskEvents.PublishCreated(db, entity, teamId, user.Id);
            await db.SaveChangesAsync(ct);
            return await db.Tasks.AsNoTracking().Where(t => t.Id == entity.Id).Select(TaskProjections.ToTask).SingleAsync(ct);
        }, ct);
        ResponseHeaders.Created(HttpContext, $"/v1/tasks/{task.Id}", task.Version, replayed);
        await Send.ResponseAsync(task, StatusCodes.Status201Created, ct);
    }
}
```

**File: `src/Tasks/Endpoints/GetTaskEndpoint.cs`**
```csharp
using FastEndpoints;
using Microsoft.EntityFrameworkCore;
using TasksTeams.BuildingBlocks.Http;
using TasksTeams.Identity.Contracts;
using TasksTeams.Tasks.Data;
using TasksTeams.Teams.Contracts;

namespace TasksTeams.Tasks.Endpoints;

internal sealed class GetTaskRequest
{
    public Guid TaskId { get; set; }

    [FromHeader("If-None-Match", IsRequired = false)]
    public string? IfNoneMatch { get; set; }
}

// GET /v1/tasks/{taskId}: answers 304 with no body when the client's If-None-Match is still the current ETag.
internal sealed class GetTaskEndpoint(TasksDbContext db, TaskAccess access) : Endpoint<GetTaskRequest, TaskDto>
{
    public override void Configure()
    {
        Get("/v1/tasks/{taskId}");
        Policies(AccessPolicies.Read);
    }

    public override async Task HandleAsync(GetTaskRequest req, CancellationToken ct)
    {
        await access.RequireTaskAsync(req.TaskId, TeamLevel.Member, ct);
        var task = await db.Tasks.AsNoTracking().Where(t => t.Id == req.TaskId).Select(TaskProjections.ToTask).SingleAsync(ct);
        ETags.Set(HttpContext, task.Version);
        if (ETags.IsNotModified(req.IfNoneMatch, task.Version))
        {
            HttpContext.Response.StatusCode = StatusCodes.Status304NotModified;
            await HttpContext.Response.CompleteAsync();
            return;
        }
        await Send.OkAsync(task, ct);
    }
}
```
`If-None-Match` is the read-side partner of the ETag: "send it only if it is not still version 2". A cache holding version 2 receives `304 Not Modified` and no body.

**File: `src/Tasks/Endpoints/ListTasksEndpoint.cs`**
```csharp
using FastEndpoints;
using Microsoft.EntityFrameworkCore;
using TasksTeams.BuildingBlocks.Data;
using TasksTeams.BuildingBlocks.Http;
using TasksTeams.BuildingBlocks.Problems;
using TasksTeams.Identity.Contracts;
using TasksTeams.Tasks.Data;
using TasksTeams.Teams.Contracts;

namespace TasksTeams.Tasks.Endpoints;

internal sealed class ListTasksRequest
{
    public Guid ProjectId { get; set; }
    public List<string>? Status { get; set; }
    public List<string>? Priority { get; set; }
    public Guid? AssigneeId { get; set; }
    public DateOnly? DueBefore { get; set; }
    public DateOnly? DueAfter { get; set; }
    public string? Q { get; set; }
    public string? Sort { get; set; }
    public int? Limit { get; set; }
    public string? Cursor { get; set; }
}

// GET /v1/projects/{projectId}/tasks: filters, three sort orders and keyset paging.
internal sealed class ListTasksEndpoint(TasksDbContext db, TaskAccess access) : Endpoint<ListTasksRequest, Paged<TaskDto>>
{
    public override void Configure()
    {
        Get("/v1/projects/{projectId}/tasks");
        Policies(AccessPolicies.Read);
    }

    public override async Task HandleAsync(ListTasksRequest req, CancellationToken ct)
    {
        var limit = Paging.CheckLimit(req.Limit);
        var sort = Paging.CheckSort(req.Sort, "dueDate");
        var statuses = req.Status ?? [];
        var priorities = req.Priority ?? [];
        if (statuses.Any(s => !TaskRules.Statuses.Contains(s)) || priorities.Any(p => !TaskRules.Priorities.Contains(p)))
        {
            throw ProblemException.BadRequest("status or priority is not one of the allowed values.");
        }
        await access.RequireProjectAsync(req.ProjectId, TeamLevel.Member, ct);

        var query = db.Tasks.AsNoTracking().Where(t => t.ProjectId == req.ProjectId);
        if (statuses.Count > 0)
        {
            query = query.Where(t => statuses.Contains(t.Status));
        }
        if (priorities.Count > 0)
        {
            query = query.Where(t => priorities.Contains(t.Priority));
        }
        if (req.AssigneeId is { } assignee)
        {
            query = query.Where(t => t.AssigneeId == assignee);
        }
        if (req.DueBefore is { } before)
        {
            query = query.Where(t => t.DueDate <= before);
        }
        if (req.DueAfter is { } after)
        {
            query = query.Where(t => t.DueDate >= after);
        }
        if (!string.IsNullOrWhiteSpace(req.Q))
        {
            var pattern = Like.Contains(req.Q.Trim());
            query = query.Where(t => EF.Functions.ILike(t.Title, pattern, Like.EscapeChar));
        }

        var page = sort == "dueDate"
            ? await Paging.ToPageAsync(AfterDueCursor(query, req.Cursor)
                    .OrderBy(t => t.DueDate == null).ThenBy(t => t.DueDate).ThenBy(t => t.Id)
                    .Select(TaskProjections.ToTask), limit,
                t => Paging.Encode(t.DueDate?.ToString("O"), t.Id.ToString()), ct)
            : await Paging.ToPageAsync(query.AfterCreatedCursor(req.Cursor, sort == "-createdAt")
                    .OrderByCreated(sort == "-createdAt")
                    .Select(TaskProjections.ToTask), limit,
                t => Paging.CreatedCursor(t.CreatedAt, t.Id), ct);
        await Send.OkAsync(page, ct);
    }

    // Order is due date ascending with undated tasks last, so "after" the last undated task means only undated tasks.
    private static IQueryable<TaskItem> AfterDueCursor(IQueryable<TaskItem> query, string? cursor)
    {
        if (cursor is null)
        {
            return query;
        }
        var data = Paging.Decode(cursor);
        var id = Paging.ParseId(data.Id);
        if (data.Value is null)
        {
            return query.Where(t => t.DueDate == null && t.Id.CompareTo(id) > 0);
        }
        if (!DateOnly.TryParseExact(data.Value, "O", out var due))
        {
            throw ProblemException.BadRequest("The cursor is not valid.");
        }
        return query.Where(t => t.DueDate == null || t.DueDate > due || (t.DueDate == due && t.Id.CompareTo(id) > 0));
    }
}
```
This is the one list with real query logic: filters build one `IQueryable` step by step (nothing runs until `ToPageAsync`), the user's search text goes through `Like.Contains` so `%` and `_` typed by a caller are matched literally, and two paging strategies exist because "due date, undated last" needs a cursor that stores the date. The query is **one SQL statement** regardless of how many filters apply.

**File: `src/Tasks/Endpoints/UpdateTaskEndpoint.cs`**
```csharp
using FastEndpoints;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using TasksTeams.BuildingBlocks.Data;
using TasksTeams.BuildingBlocks.Http;
using TasksTeams.BuildingBlocks.Messaging;
using TasksTeams.Identity.Contracts;
using TasksTeams.Tasks.Data;
using TasksTeams.Teams.Contracts;

namespace TasksTeams.Tasks.Endpoints;

internal sealed class UpdateTaskRequest
{
    public Guid TaskId { get; set; }

    [FromHeader("If-Match", IsRequired = false)]
    public string? IfMatch { get; set; }

    public Optional<string> Title { get; set; }
    public Optional<string> Description { get; set; }
    public Optional<string> Status { get; set; }
    public Optional<string> Priority { get; set; }
    public Optional<Guid?> AssigneeId { get; set; }
    public Optional<DateOnly?> DueDate { get; set; }
}

internal sealed class UpdateTaskValidator : Validator<UpdateTaskRequest>
{
    public UpdateTaskValidator()
    {
        RuleFor(x => x)
            .Must(x => x.Title.IsSet || x.Description.IsSet || x.Status.IsSet || x.Priority.IsSet || x.AssigneeId.IsSet || x.DueDate.IsSet)
            .WithMessage("send at least one field to change");
        When(x => x.Title.IsSet, () => RuleFor(x => x.Title.Value).Must(TaskRules.IsTitle)
            .OverridePropertyName("Title").WithMessage("must be between 1 and 200 characters"));
        When(x => x.Description.IsSet, () => RuleFor(x => x.Description.Value).Must(TaskRules.IsDescription)
            .OverridePropertyName("Description").WithMessage("must be at most 10000 characters"));
        When(x => x.Status.IsSet, () => RuleFor(x => x.Status.Value)
            .Must(s => s is not null && TaskRules.Statuses.Contains(s))
            .OverridePropertyName("Status").WithMessage("must be todo, in_progress, blocked, done or cancelled"));
        When(x => x.Priority.IsSet, () => RuleFor(x => x.Priority.Value)
            .Must(p => p is not null && TaskRules.Priorities.Contains(p))
            .OverridePropertyName("Priority").WithMessage("must be low, medium, high or urgent"));
    }
}

// PATCH /v1/tasks/{taskId} (any member): JSON Merge Patch. A field that is absent stays; null clears assigneeId and dueDate.
// If-Match is checked twice: against the row we just read (a clear 412) and again by the UPDATE itself (version = expected).
internal sealed class UpdateTaskEndpoint(TasksDbContext db, ICurrentUser user, TaskAccess access)
    : Endpoint<UpdateTaskRequest, TaskDto>
{
    public override void Configure()
    {
        Patch("/v1/tasks/{taskId}");
        Policies(AccessPolicies.Write);
    }

    public override async Task HandleAsync(UpdateTaskRequest req, CancellationToken ct)
    {
        var teamId = await access.RequireTaskAsync(req.TaskId, TeamLevel.Member, ct);
        var expected = ETags.RequireIfMatch(req.IfMatch);
        if (req.AssigneeId.IsSet)
        {
            await access.EnsureAssigneeAsync(teamId, req.AssigneeId.Value, ct);
        }
        var task = await db.Tasks.SingleAsync(t => t.Id == req.TaskId, ct);
        ETags.EnsureCurrent(task.Version, expected, "task");
        var previousStatus = task.Status;
        var previousAssignee = task.AssigneeId;
        var changes = new Dictionary<string, object?>();
        if (req.Title.IsSet)
        {
            task.Title = req.Title.Value!.Trim();
            changes["title"] = task.Title;
        }
        if (req.Description.IsSet)
        {
            task.Description = req.Description.Value!;
            changes["description"] = task.Description;
        }
        if (req.Status.IsSet)
        {
            task.Status = req.Status.Value!;
            changes["status"] = task.Status;
        }
        if (req.Priority.IsSet)
        {
            task.Priority = req.Priority.Value!;
            changes["priority"] = task.Priority;
        }
        if (req.AssigneeId.IsSet)
        {
            task.AssigneeId = req.AssigneeId.Value;
            changes["assigneeId"] = task.AssigneeId;
        }
        if (req.DueDate.IsSet)
        {
            task.DueDate = req.DueDate.Value;
            changes["dueDate"] = task.DueDate;
        }
        if (db.HasChanges(task))
        {
            TaskEvents.PublishChanged(db, task, teamId, user.Id, previousStatus, previousAssignee, changes);
        }
        await db.SaveChangesAsync(ct);
        var updated = await db.Tasks.AsNoTracking().Where(t => t.Id == req.TaskId).Select(TaskProjections.ToTask).SingleAsync(ct);
        ETags.Set(HttpContext, updated.Version);
        await Send.OkAsync(updated, ct);
    }
}
```
Two layers protect against a lost update. `EnsureCurrent` compares the client's version with the row it just read and gives the helpful message "current version 4". Then `SaveChangesAsync` sends `UPDATE ... WHERE id = @id AND version = 3`: if another request changed the row **between** the read and the write, zero rows match and EF Core throws `DbUpdateConcurrencyException`, which `DbErrors` turns into the same 412. The first check is for the human, the second is for the race.

**File: `src/Tasks/Endpoints/DeleteTaskEndpoint.cs`**
```csharp
using FastEndpoints;
using Microsoft.EntityFrameworkCore;
using TasksTeams.BuildingBlocks.Http;
using TasksTeams.BuildingBlocks.Messaging;
using TasksTeams.BuildingBlocks.Problems;
using TasksTeams.Identity.Contracts;
using TasksTeams.SharedKernel;
using TasksTeams.Tasks.Data;
using TasksTeams.Teams.Contracts;

namespace TasksTeams.Tasks.Endpoints;

internal sealed class DeleteTaskRequest
{
    public Guid TaskId { get; set; }

    [FromHeader("If-Match", IsRequired = false)]
    public string? IfMatch { get; set; }
}

// DELETE /v1/tasks/{taskId} (lead or admin): If-Match is optional here; when sent, the version must match.
internal sealed class DeleteTaskEndpoint(TasksDbContext db, ICurrentUser user, TaskAccess access) : Endpoint<DeleteTaskRequest>
{
    public override void Configure()
    {
        Delete("/v1/tasks/{taskId}");
        Policies(AccessPolicies.Write);
    }

    public override async Task HandleAsync(DeleteTaskRequest req, CancellationToken ct)
    {
        await access.RequireTaskAsync(req.TaskId, TeamLevel.Lead, ct);
        int? expected = req.IfMatch is null ? null : ETags.RequireIfMatch(req.IfMatch);
        var task = await db.Tasks.SingleOrDefaultAsync(t => t.Id == req.TaskId, ct) ?? throw ProblemException.NotFound("Task");
        if (expected is { } version)
        {
            ETags.EnsureCurrent(task.Version, version, "task");
        }
        db.Tasks.Remove(task);
        db.Publish(EntityChanged.Create("task", task.Id, AuditActions.Delete, user.Id,
            new { title = task.Title, projectId = task.ProjectId }));
        await db.SaveChangesAsync(ct);
        await Send.NoContentAsync(ct);
    }
}
```

**File: `src/Tasks/Endpoints/CompleteTaskEndpoint.cs`**
```csharp
using FastEndpoints;
using Microsoft.EntityFrameworkCore;
using TasksTeams.BuildingBlocks.Http;
using TasksTeams.BuildingBlocks.Problems;
using TasksTeams.Identity.Contracts;
using TasksTeams.Tasks.Data;
using TasksTeams.Teams.Contracts;

namespace TasksTeams.Tasks.Endpoints;

internal sealed class CompleteTaskRequest
{
    public Guid TaskId { get; set; }

    [FromHeader("If-Match", IsRequired = false)]
    public string? IfMatch { get; set; }
}

// POST /v1/tasks/{taskId}/complete (any member). The platform did this in the stored function complete_task: check the version,
// refuse a cancelled task, do nothing for a task that is already done. Here the module does it, with the same answers.
internal sealed class CompleteTaskEndpoint(TasksDbContext db, ICurrentUser user, TaskAccess access)
    : Endpoint<CompleteTaskRequest, TaskDto>
{
    public override void Configure()
    {
        Post("/v1/tasks/{taskId}/complete");
        Policies(AccessPolicies.Write);
    }

    public override async Task HandleAsync(CompleteTaskRequest req, CancellationToken ct)
    {
        var teamId = await access.RequireTaskAsync(req.TaskId, TeamLevel.Member, ct);
        var expected = ETags.RequireIfMatch(req.IfMatch);
        var task = await db.Tasks.SingleAsync(t => t.Id == req.TaskId, ct);
        ETags.EnsureCurrent(task.Version, expected, "task");
        if (task.Status == "cancelled")
        {
            throw ProblemException.Conflict("A cancelled task cannot be completed.");
        }
        if (task.Status != "done")
        {
            var previousStatus = task.Status;
            task.Status = "done";
            TaskEvents.PublishChanged(db, task, teamId, user.Id, previousStatus, task.AssigneeId,
                new Dictionary<string, object?> { ["status"] = "done" });
            await db.SaveChangesAsync(ct);
        }
        var result = await db.Tasks.AsNoTracking().Where(t => t.Id == req.TaskId).Select(TaskProjections.ToTask).SingleAsync(ct);
        ETags.Set(HttpContext, result.Version);
        await Send.OkAsync(result, ct);
    }
}
```
**What was lost by dropping the stored function:** the platform's `complete_task` took a row lock (`SELECT ... FOR UPDATE`) so two completions queued up. Here two concurrent requests both read version 3; the first `UPDATE` wins, the second finds zero rows and answers 412. The outcome is the same for the client (a retry succeeds) but there is no queueing and the loser is told to re-read. **What was gained:** the rule lives in the module that owns tasks, in C# you can unit test, and it publishes its event in the same transaction.

**File: `src/Tasks/Endpoints/ReassignTaskEndpoint.cs`**
```csharp
using FastEndpoints;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using TasksTeams.BuildingBlocks.Http;
using TasksTeams.BuildingBlocks.Messaging;
using TasksTeams.BuildingBlocks.Problems;
using TasksTeams.Identity.Contracts;
using TasksTeams.Tasks.Data;
using TasksTeams.Teams.Contracts;

namespace TasksTeams.Tasks.Endpoints;

internal sealed class ReassignTaskRequest
{
    public Guid TaskId { get; set; }

    [FromHeader("If-Match", IsRequired = false)]
    public string? IfMatch { get; set; }

    // Optional<T> so that a missing assigneeId (an error) differs from an explicit null (unassign).
    public Optional<Guid?> AssigneeId { get; set; }
}

internal sealed class ReassignTaskValidator : Validator<ReassignTaskRequest>
{
    public ReassignTaskValidator()
    {
        RuleFor(x => x.AssigneeId.IsSet).Equal(true).OverridePropertyName("AssigneeId")
            .WithMessage("is required; send null to unassign");
    }
}

// POST /v1/tasks/{taskId}/reassign (lead or admin). The platform did this in the stored function reassign_task, whose join to
// the team members is the reason it cannot live in this module's SQL: the members belong to the Teams module.
internal sealed class ReassignTaskEndpoint(TasksDbContext db, ICurrentUser user, TaskAccess access)
    : Endpoint<ReassignTaskRequest, TaskDto>
{
    public override void Configure()
    {
        Post("/v1/tasks/{taskId}/reassign");
        Policies(AccessPolicies.Write);
    }

    public override async Task HandleAsync(ReassignTaskRequest req, CancellationToken ct)
    {
        var teamId = await access.RequireTaskAsync(req.TaskId, TeamLevel.Lead, ct);
        var expected = ETags.RequireIfMatch(req.IfMatch);
        var task = await db.Tasks.SingleAsync(t => t.Id == req.TaskId, ct);
        ETags.EnsureCurrent(task.Version, expected, "task");
        if (task.Status is "done" or "cancelled")
        {
            throw ProblemException.Conflict($"A {task.Status} task cannot be reassigned.");
        }
        await access.EnsureAssigneeAsync(teamId, req.AssigneeId.Value, ct);
        var previousAssignee = task.AssigneeId;
        task.AssigneeId = req.AssigneeId.Value;
        if (db.HasChanges(task))
        {
            TaskEvents.PublishChanged(db, task, teamId, user.Id, task.Status, previousAssignee,
                new Dictionary<string, object?> { ["assigneeId"] = task.AssigneeId });
        }
        await db.SaveChangesAsync(ct);
        var result = await db.Tasks.AsNoTracking().Where(t => t.Id == req.TaskId).Select(TaskProjections.ToTask).SingleAsync(ct);
        ETags.Set(HttpContext, result.Version);
        await Send.OkAsync(result, ct);
    }
}
```
The order of checks is the order of the platform's stored function: version (412), status (409), assignee in team (422).

### Step 6. Comment endpoints
**File: `src/Tasks/Endpoints/ListCommentsEndpoint.cs`**
```csharp
using FastEndpoints;
using Microsoft.EntityFrameworkCore;
using TasksTeams.BuildingBlocks.Http;
using TasksTeams.Identity.Contracts;
using TasksTeams.Tasks.Data;
using TasksTeams.Teams.Contracts;

namespace TasksTeams.Tasks.Endpoints;

// GET /v1/tasks/{taskId}/comments: oldest first, so a conversation reads from the top.
// The authors' names come from the Identity contract in one batched call for the whole page.
internal sealed class ListCommentsEndpoint(TasksDbContext db, TaskAccess access, IIdentityApi identity)
    : Endpoint<CommentPageRequest, Paged<CommentDto>>
{
    public override void Configure()
    {
        Get("/v1/tasks/{taskId}/comments");
        Policies(AccessPolicies.Read);
    }

    public override async Task HandleAsync(CommentPageRequest req, CancellationToken ct)
    {
        var limit = Paging.CheckLimit(req.Limit);
        await access.RequireTaskAsync(req.TaskId, TeamLevel.Member, ct);
        var ordered = db.Comments.AsNoTracking()
            .Where(c => c.TaskId == req.TaskId)
            .AfterCreatedCursor(req.Cursor, descending: false)
            .OrderByCreated(descending: false);
        var rows = await Paging.ToPageAsync(ordered.Select(TaskProjections.ToCommentRow), limit,
            c => Paging.CreatedCursor(c.CreatedAt, c.Id), ct);
        var authors = await identity.GetUsersAsync(rows.Items.Select(c => c.AuthorId), ct);
        var items = rows.Items
            .Select(c => new CommentDto(c.Id, c.TaskId,
                authors.GetValueOrDefault(c.AuthorId) ?? new UserSummary(c.AuthorId, "unknown", "Unknown user"), c.Body, c.CreatedAt))
            .ToList();
        await Send.OkAsync(new Paged<CommentDto>(items, rows.Page), ct);
    }
}
```

**File: `src/Tasks/Endpoints/CreateCommentEndpoint.cs`**
```csharp
using FastEndpoints;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using TasksTeams.BuildingBlocks.Data;
using TasksTeams.BuildingBlocks.Http;
using TasksTeams.BuildingBlocks.Messaging;
using TasksTeams.Identity.Contracts;
using TasksTeams.SharedKernel;
using TasksTeams.Tasks.Data;
using TasksTeams.Teams.Contracts;

namespace TasksTeams.Tasks.Endpoints;

internal sealed class CreateCommentRequest
{
    public Guid TaskId { get; set; }

    public string Body { get; set; } = "";

    [FromHeader("Idempotency-Key", IsRequired = false)]
    public string? IdempotencyKey { get; set; }
}

internal sealed class CreateCommentValidator : Validator<CreateCommentRequest>
{
    public CreateCommentValidator()
    {
        RuleFor(x => x.Body).Must(body => body.Trim().Length is >= 1 and <= 2000)
            .WithMessage("must be between 1 and 2000 characters");
    }
}

// POST /v1/tasks/{taskId}/comments (any member): the author is always the caller.
internal sealed class CreateCommentEndpoint(TasksDbContext db, ICurrentUser user, TaskAccess access, IIdentityApi identity)
    : Endpoint<CreateCommentRequest, CommentDto>
{
    public override void Configure()
    {
        Post("/v1/tasks/{taskId}/comments");
        Policies(AccessPolicies.Write);
    }

    public override async Task HandleAsync(CreateCommentRequest req, CancellationToken ct)
    {
        await access.RequireTaskAsync(req.TaskId, TeamLevel.Member, ct);
        var authors = await identity.GetUsersAsync([user.Id], ct);
        var author = authors.GetValueOrDefault(user.Id) ?? new UserSummary(user.Id, user.Username, user.DisplayName ?? user.Username);
        var (comment, replayed) = await TasksTeams.BuildingBlocks.Data.Idempotency.RunAsync(db, user.Id, HttpContext, req.IdempotencyKey, req, async () =>
        {
            var entity = new Comment { TaskId = req.TaskId, AuthorId = user.Id, Body = req.Body.Trim() };
            db.Comments.Add(entity);
            db.Publish(EntityChanged.Create("comment", entity.Id, AuditActions.Create, user.Id, new { taskId = entity.TaskId }));
            await db.SaveChangesAsync(ct);
            return new CommentDto(entity.Id, entity.TaskId, author, entity.Body, entity.CreatedAt);
        }, ct);
        ResponseHeaders.Created(HttpContext, $"/v1/comments/{comment.Id}", null, replayed);
        await Send.ResponseAsync(comment, StatusCodes.Status201Created, ct);
    }
}
```

**File: `src/Tasks/Endpoints/DeleteCommentEndpoint.cs`**
```csharp
using FastEndpoints;
using Microsoft.EntityFrameworkCore;
using TasksTeams.BuildingBlocks.Messaging;
using TasksTeams.BuildingBlocks.Problems;
using TasksTeams.Identity.Contracts;
using TasksTeams.SharedKernel;
using TasksTeams.Tasks.Data;
using TasksTeams.Teams.Contracts;

namespace TasksTeams.Tasks.Endpoints;

// DELETE /v1/comments/{commentId}: the author may delete their own comment; otherwise a team lead or an admin is needed.
internal sealed class DeleteCommentEndpoint(TasksDbContext db, ICurrentUser user, TaskAccess access) : Endpoint<CommentIdRequest>
{
    public override void Configure()
    {
        Delete("/v1/comments/{commentId}");
        Policies(AccessPolicies.Write);
    }

    public override async Task HandleAsync(CommentIdRequest req, CancellationToken ct)
    {
        var comment = await db.Comments
            .Include(c => c.TaskItem!)
            .ThenInclude(t => t.Project)
            .SingleOrDefaultAsync(c => c.Id == req.CommentId, ct) ?? throw ProblemException.NotFound("Comment");
        var teamId = comment.TaskItem!.Project!.TeamId;
        await access.RequireTeamAsync(teamId, comment.AuthorId == user.Id ? TeamLevel.Member : TeamLevel.Lead, ct, "Comment");
        db.Comments.Remove(comment);
        db.Publish(EntityChanged.Create("comment", comment.Id, AuditActions.Delete, user.Id, new { taskId = comment.TaskId }));
        await db.SaveChangesAsync(ct);
        await Send.NoContentAsync(ct);
    }
}
```

### Step 7. The module entry
**File: `src/Tasks/TasksModule.cs`** (replaces the chapter 1 file)
```csharp
using System.Reflection;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using TasksTeams.BuildingBlocks.Data;
using TasksTeams.Tasks.Data;

namespace TasksTeams.Tasks;

internal static class ModuleInfo
{
    public const string Name = "Tasks";
    public const string Schema = "tasks";
}

public static class TasksModule
{
    public static Assembly Assembly => typeof(TasksModule).Assembly;

    public static IServiceCollection AddTasksModule(this IServiceCollection services)
    {
        services.AddDbContext<TasksDbContext>((provider, options) =>
            options.UseNpgsql(provider.GetRequiredService<NpgsqlDataSource>()));
        services.AddScoped<TaskAccess>();
        services.AddSingleton(new ModuleMigrations(ModuleInfo.Schema, Assembly));
        return services;
    }
}
```
Notice what is **not** here: no `ITasksApi`. Nobody asks the Tasks module anything; it only announces. The Host's `Program.cs` already calls `AddTasksModule()`, so nothing else changes. Four request bodies for the next section:

**File: `requests/new-project.json`**
```json
{"key":"OPS","name":"Operations","description":"Keeps production running."}
```

**File: `requests/new-task.json`**
```json
{"title":"Rotate the signing keys","priority":"high","dueDate":"2027-06-30"}
```

**File: `requests/patch-task.json`**
```json
{"status":"in_progress"}
```

**File: `requests/reassign-bob.json`**
```json
{"assigneeId":"b0b00000-0000-4000-8000-000000000002"}
```

## Run it
Folder: `monolith`. Shell: PowerShell on Windows (macOS and Linux: `curl` instead of `curl.exe`, `python3` instead of `python`).

1. Stop the Host if it still runs (Ctrl+C in its terminal). Start Postgres and Keycloak if they are not up (expected, typical: lines ending in `Healthy`), then run the tests and start the Host. The Host keeps running and uses this terminal; leave it open:
   ```powershell
   docker compose -p monolith up -d --wait
   dotnet test
   dotnet run --project src/Host
   ```
2. Open a **second** terminal and `cd` into `monolith`. `scripts/call.py` (Python 3.10 or newer) prints the status line, the interesting headers and the compact JSON. The dev stand-in makes every call "alice" unless you add the `X-Dev-User` header, so `--as` is ignored until chapter 4. Run the calls one after the other:
```powershell
python scripts/call.py GET /v1/tasks/7a500000-0000-4000-8000-000000000004
python scripts/call.py PATCH /v1/tasks/7a500000-0000-4000-8000-000000000004 status=in_progress --if-match 1
python scripts/call.py PATCH /v1/tasks/7a500000-0000-4000-8000-000000000004 title=Late --if-match 1
python scripts/call.py PATCH /v1/tasks/7a500000-0000-4000-8000-000000000004 title=NoPrecondition
python scripts/call.py GET /v1/tasks/7a500000-0000-4000-8000-000000000004 --if-none-match 2
python scripts/call.py POST /v1/tasks/7a500000-0000-4000-8000-000000000004/complete --if-match 2
curl.exe -s -i -X POST -H "X-Dev-User: bob" -H "Content-Type: application/json" -d "@requests/reassign-bob.json" http://127.0.0.1:8000/v1/tasks/7a500000-0000-4000-8000-000000000004/reassign
python scripts/call.py GET "/v1/projects/9a000000-0000-4000-8000-000000000001/tasks?limit=2&sort=createdAt"
docker compose -p monolith exec -T db psql -U tasks_admin -d tasksteams -tA -c "SELECT type FROM tasks.outbox_messages ORDER BY seq"
python scripts/conformance.py
```

3. When you are done, stop the Host with Ctrl+C in the first terminal. Keep the containers for chapter 4, or remove everything (this deletes the data): `docker compose -p monolith down -v --remove-orphans`.

**Predict before you run.** (1) What `ETag` does the first call print and what `version` does the PATCH return? (2) What do the third and fourth calls answer, and do they change the outbox? (3) What does the 304 call print? (4) After all of this, how many rows does `tasks.outbox_messages` hold, and which types? (5) What do bob's reassign and the conformance script answer?

Expected output (typical; ids shown, times vary), in the order of the questions:
(1) The first call prints `HTTP 200 OK` and `ETag: "1"` and a body with `"status":"todo"`, `"assigneeId":null`, `"version":1`. The PATCH prints `HTTP 200 OK`, `ETag: "2"` and `"status":"in_progress"`, `"version":2`.
(2) The third call prints `HTTP 412 Precondition Failed` with `"title":"Precondition failed"` and the detail `The task changed since you read it (current version 2).`; the fourth prints `HTTP 428 Precondition Required` with the detail `The If-Match header is required for this request.` Neither writes anything: the outbox does not change, because the endpoint throws before it publishes.
(3) `HTTP 304 Not Modified` and no body. The complete call prints `HTTP 200 OK`, `ETag: "3"`, `"status":"done"` and a non-null `completedAt`.
(4) The outbox query prints three lines, one per event written by the two successful changes: the status PATCH wrote one audit event; the completion wrote an audit event and `TaskCompleted`. Nothing in the module delivers them yet (chapter 5):
```text
audit.entity-changed.v1
audit.entity-changed.v1
tasks.task-completed.v1
```
(5) Bob's reassign prints `HTTP/1.1 403 Forbidden` and a problem body with `"detail":"Only a team lead or an admin can do this."` (bob is a plain member of Platform Team; the 403 comes before any `If-Match` check). The list call prints two tasks and a `nextCursor`. The conformance script ends with `14 passed, 4 failed`; the failing lines start `FAIL  me: header RateLimit-Limit missing or not a number`, `FAIL  401 without token: expected HTTP 401, got 200`, `FAIL  403 for member on admin route: expected HTTP 403, got 404` and `FAIL  audit log: expected HTTP 200, got 404`.

Expected output (typical), the tail of `dotnet build` and `dotnet test`, the health call, the first `psql` query, the start of the seed task list (`GET /v1/projects/9a000000-0000-4000-8000-000000000001/tasks?limit=2`) and the passing lines of the conformance script (ids and times vary):
```text
    0 Error(s)
Passed!  - Failed: 0, Passed: <total>, Skipped: 0, Total: <total>
{"status":"ok","version":"1.0.0","database":"up"}
identity
migrations
tasks
teams
{"items":[...],"page":{"limit":2,"nextCursor":"<cursor>"}}
PASS  create team (201, Location and ETag set, team <id>)
PASS  create project (201, project <id>)
PASS  create task with Idempotency-Key (created once, replay returned the same task, other body gave 422)
PASS  get task with ETag (ETag "1", If-None-Match gave 304)
PASS  stale If-Match gives 412 (stale If-Match gave 412, missing If-Match gave 428)
PASS  cursor pagination (2 + 1 tasks, no overlap, last page has nextCursor null)
14 passed, 4 failed
```

## How it works
1. **A request through the Tasks module.** Policy check (scope and role) by the pipeline; the endpoint calls `TaskAccess`, which reads *its own* tables for the team id and asks `ITeamsApi` about that team; then the endpoint works with `TasksDbContext` only.
2. **Optimistic concurrency, end to end.** The database trigger increments `version` on a real change. EF Core reads it back and the endpoint returns it as the `ETag`. The client sends it back as `If-Match`. Missing means 428, stale means 412, and the check is repeated by the `UPDATE` itself. "Optimistic" means nobody is locked out; a conflict is detected afterwards and the loser retries.
3. **Idempotency inside the transaction.** The creates use `Idempotency.RunAsync`: the key row, the new row and the outbox rows commit or roll back together.
4. **Events are decided in one place.** `TaskEvents` is the only code that knows when an assignment or a completion is an *event*; the endpoints stay about HTTP.
5. **Misconception to drop:** "calling `ITeamsApi` in-process is free, so call it as often as you like". It is cheap today because it is a method call and a primary-key query. It is also exactly the call that becomes a network round trip with a timeout, retries and a failure mode when Teams is extracted. Count them now; chapter 6 shows how to see them in traces.

## Try it
Starter in `exercise/starter`, solution in `exercise/solution`: harden `If-Match`.

1. **Guided.** Copy `exercise/starter/src/BuildingBlocks/Http/ETags.cs` over `src/BuildingBlocks/Http/ETags.cs`. Fill `TODO 1`: a weak validator such as `W/"3"` must be refused with a 400 (`ProblemException.BadRequest`) and a clear message. Create the header file `requests/weak-if-match.txt` containing exactly one line, `If-Match: W/"2"` (a file avoids PowerShell quoting problems). Restart the Host (`dotnet run --project src/Host`) and call a PATCH with that header; the expected answer is `HTTP/1.1 400 Bad Request` with the message you wrote as `detail` (the solution below uses `If-Match needs a strong ETag; weak tags such as W/"3" are not accepted.`):
   ```powershell
   curl.exe -s -i -X PATCH -H "Content-Type: application/json" -H "@requests/weak-if-match.txt" -d "@requests/patch-task.json" http://127.0.0.1:8000/v1/tasks/7a500000-0000-4000-8000-000000000004
   ```
2. **Change.** Fill `TODO 2`: the value `*` ("any version") must also be a 400, because it would switch the lost-update protection off. Explain in one sentence why a *read* with `If-None-Match: *` is a different case.
3. **Stretch (no single answer).** The platform contract has `If-None-Match` only on `GET /v1/tasks/{id}`. Sketch what you would change in the contract, the Teams and Tasks endpoints and the tests to offer it for teams and projects too. Who must agree before you change `openapi.yaml`?

<details><summary>Solution</summary>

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

    // Missing header: 428. Anything that is not a quoted number (weak tags and * included): 400.
    public static int RequireIfMatch(string? ifMatch)
    {
        if (string.IsNullOrWhiteSpace(ifMatch))
        {
            throw ProblemException.PreconditionRequired();
        }
        var text = ifMatch.Trim();
        if (text.StartsWith("W/", StringComparison.Ordinal))
        {
            throw ProblemException.BadRequest("If-Match needs a strong ETag; weak tags such as W/\"3\" are not accepted.");
        }
        if (text == "*")
        {
            throw ProblemException.BadRequest("If-Match: * is not accepted; send the ETag of the version you read.");
        }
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
Why the extra care: HTTP says `If-Match` uses the *strong* comparison, and `*` matches any existing representation, which would let a client skip the version check. For a read, `If-None-Match: *` means "only if nothing exists", a different and harmless question. For the stretch: the contract (a platform change, so a decision of the platform maintainers and every backend and client), the endpoints, the conformance script and the clients that cache would all move together; the platform TDD lists this as an open item of contract v1.1.

</details>

## Check yourself
1. Two clients read a task at version 3 and both send `PATCH` with `If-Match: "3"` at the same moment. What do they get, and which mechanism decides? <details><summary>Answer</summary>One gets 200 (version 4). The other gets 412: either `EnsureCurrent` (if it read after the first commit) or the zero-rows `UPDATE` and `DbUpdateConcurrencyException` (if it read before). The `version` in the `WHERE` of the `UPDATE` is the decisive mechanism.</details>
2. Why does a PATCH that sends the same title that is already stored not publish an audit event? <details><summary>Answer</summary>`db.HasChanges(task)` is false (no property changed), so `PublishChanged` is skipped; EF writes no UPDATE and the trigger would not have bumped the version either.</details>
3. **Predict:** a lead of another team calls `GET /v1/tasks/<id of a Platform Team task>`. What status, and why not 403? <details><summary>Answer</summary>404. `TaskAccess` asks Teams: the caller is not a member of the task's team, so `Decide` gives `NotFound`; 403 would confirm that the id exists.</details>
4. Why are filters in `ListTasksEndpoint` applied with `query = query.Where(...)` instead of building a SQL string? <details><summary>Answer</summary>Every value stays a SQL parameter, so injection is impossible, and EF Core still sends one statement.</details>

## Common mistakes
| Symptom or error text | Cause | Fix |
|---|---|---|
| `Bind for 127.0.0.1:5432 failed: port is already allocated` (or 8180), or `Failed to bind to address http://127.0.0.1:8000` | Another program or stack holds the port | Find and stop it ([README, section 3](../../README.md#3-configure)) |
| `412` right after your own PATCH | You reused the `If-Match` of the previous call; every successful change bumps the version | Read the new `ETag` from the previous answer |
| `428 Precondition Required` | `PATCH`, `complete` and `reassign` need `If-Match` | Send `--if-match <version>` (or the header) |
| `404` for a project that exists | The project's team does not exist or the caller is neither a member nor an admin | Check the team id, use `X-Dev-User: alice` (admin) |
| `422` with `"/assigneeId"` or "The assignee is not a member of the project's team." | The new assignee belongs to another team | Pick a member from `GET /v1/teams/{id}/members` |
| `409` with code `project_archived` | Tasks cannot be added to an archived project | `PATCH` the project with `archived=false` first |
| The conformance script says `14 passed, 4 failed` | That is the expected state of this chapter | Continue with chapters 4 and 5 |
| `Npgsql.PostgresException ... permission denied for table outbox_messages` (typical message) | The grants of `V001_init.sql` were not applied (old volume) | `docker compose -p monolith down -v` and start again |
| `System.InvalidOperationException ... DbContext` model errors on start (typical message) | A property name does not match its column after snake-casing | Compare the entity and `V001_init.sql`; `UseSnakeCaseColumns()` must stay last |

## Best practice
Use a version column and the concurrency token for lost-update protection, and make the same version the HTTP ETag: one mechanism, three jobs. Source: EF Core, handling concurrency conflicts https://learn.microsoft.com/ef/core/saving/concurrency and RFC 9110 sections on ETag and conditional requests https://www.rfc-editor.org/rfc/rfc9110.

## Going further
- Compare `UpdateTaskEndpoint` with its [single-project twin](../../../backend-dotnet/source/phase-5-hardening/05-hardening/code/src/TasksApi/Features/Tasks/UpdateTaskEndpoint.cs): which lines changed because of the module boundary?
- [Design 301 specification and query object](../../../../tutorials/design/301-super-hero-to-legendary/phase-1-application-patterns/03-specification-and-query-object.md): would `ListTasksEndpoint`'s filters be clearer as a specification? What would it cost?
- RFC 7396 (JSON Merge Patch): note why arrays can only be replaced, never edited in place.

## Summary
- You wrote the Tasks module with its own schema, entities, access class and fifteen endpoints.
- You replaced two stored functions with module code plus a concurrency token and explained the differences.
- You demonstrated ETag, If-Match (412, 428), If-None-Match (304), merge patch, keyset paging and idempotent creates.
- You decided events in one place and proved that rejected requests write no events.
- You counted the contract calls that a future network boundary would turn into remote calls.

## Next lesson
04. Identity and authorization: replace the stand-in with Keycloak token validation, policies, user provisioning, rate limits, security headers and CORS.

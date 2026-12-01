using Code101.Kit;
using Code101.TasksService.Access;
using Code101.TasksService.Data;
using Code101.TasksService.Messaging;
using Microsoft.EntityFrameworkCore;

namespace Code101.TasksService.Endpoints;

// The allowed values; they match the CHECK constraints on the tasks table.
public static class TaskRules
{
    public static readonly string[] Statuses = ["todo", "in_progress", "blocked", "done", "cancelled"];
    public static readonly string[] Priorities = ["low", "medium", "high", "urgent"];

    public static bool IsTitle(string? title) => title is not null && title.Trim().Length is >= 1 and <= 200;

    public static bool IsDescription(string? text) => text is not null && text.Length <= 10000;
}

public sealed record ListTasksQuery(string[]? Status, string[]? Priority, Guid? AssigneeId, DateOnly? DueBefore, DateOnly? DueAfter,
    string? Q, string? Sort, int? Limit, string? Cursor);

public sealed class CreateTaskRequest
{
    public string Title { get; set; } = "";
    public string? Description { get; set; }
    public string? Priority { get; set; }
    public Guid? AssigneeId { get; set; }
    public DateOnly? DueDate { get; set; }
}

public sealed class UpdateTaskRequest
{
    public Optional<string> Title { get; set; }
    public Optional<string> Description { get; set; }
    public Optional<string> Status { get; set; }
    public Optional<string> Priority { get; set; }
    public Optional<Guid?> AssigneeId { get; set; }
    public Optional<DateOnly?> DueDate { get; set; }
}

public sealed class ReassignRequest
{
    // Optional<T> so that a missing assigneeId (an error) differs from an explicit null (unassign).
    public Optional<Guid?> AssigneeId { get; set; }
}

public static class TaskEndpoints
{
    public static IEndpointRouteBuilder MapTasks(this IEndpointRouteBuilder app)
    {
        var inProject = app.MapGroup("/v1/projects/{projectId}/tasks");
        inProject.MapGet("", ListAsync).RequireAuthorization(AccessPolicies.Read);
        inProject.MapPost("", CreateAsync).RequireAuthorization(AccessPolicies.Write);

        var tasks = app.MapGroup("/v1/tasks");
        tasks.MapGet("/{taskId}", GetAsync).RequireAuthorization(AccessPolicies.Read);
        tasks.MapPatch("/{taskId}", UpdateAsync).RequireAuthorization(AccessPolicies.Write);
        tasks.MapDelete("/{taskId}", DeleteAsync).RequireAuthorization(AccessPolicies.Write);
        tasks.MapPost("/{taskId}/complete", CompleteAsync).RequireAuthorization(AccessPolicies.Write);
        tasks.MapPost("/{taskId}/reassign", ReassignAsync).RequireAuthorization(AccessPolicies.Write);
        return app;
    }

    // GET /v1/projects/{projectId}/tasks: filters, three sort orders and keyset paging.
    private static async Task<IResult> ListAsync(Guid projectId, [AsParameters] ListTasksQuery q, TasksDbContext db,
        TeamAccess access, CancellationToken ct)
    {
        var limit = Paging.CheckLimit(q.Limit);
        var sort = Paging.CheckSort(q.Sort, "dueDate");
        var statuses = q.Status ?? [];
        var priorities = q.Priority ?? [];
        if (statuses.Any(s => !TaskRules.Statuses.Contains(s)) || priorities.Any(p => !TaskRules.Priorities.Contains(p)))
        {
            throw ProblemException.BadRequest("status or priority is not one of the allowed values.");
        }
        await access.RequireProjectAsync(projectId, TeamLevel.Member, ct);

        var query = db.Tasks.AsNoTracking().Where(t => t.ProjectId == projectId);
        if (statuses.Length > 0)
        {
            query = query.Where(t => statuses.Contains(t.Status));
        }
        if (priorities.Length > 0)
        {
            query = query.Where(t => priorities.Contains(t.Priority));
        }
        if (q.AssigneeId is { } assignee)
        {
            query = query.Where(t => t.AssigneeId == assignee);
        }
        if (q.DueBefore is { } before)
        {
            query = query.Where(t => t.DueDate <= before);
        }
        if (q.DueAfter is { } after)
        {
            query = query.Where(t => t.DueDate >= after);
        }
        if (!string.IsNullOrWhiteSpace(q.Q))
        {
            var pattern = Like.Contains(q.Q.Trim());
            query = query.Where(t => EF.Functions.ILike(t.Title, pattern, Like.EscapeChar));
        }

        var page = sort == "dueDate"
            ? await Paging.ToPageAsync(AfterDueCursor(query, q.Cursor)
                    .OrderBy(t => t.DueDate == null).ThenBy(t => t.DueDate).ThenBy(t => t.Id)
                    .Select(Projections.ToTask), limit,
                t => Paging.Encode(t.DueDate?.ToString("O"), t.Id.ToString()), ct)
            : await Paging.ToPageAsync(query.AfterCreatedCursor(q.Cursor, sort == "-createdAt")
                    .OrderByCreated(sort == "-createdAt")
                    .Select(Projections.ToTask), limit,
                t => Paging.CreatedCursor(t.CreatedAt, t.Id), ct);
        return Results.Ok(page);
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

    // GET /v1/tasks/{taskId}: answers 304 with no body when the client's If-None-Match is still the current ETag.
    private static async Task<IResult> GetAsync(Guid taskId, HttpContext http, TasksDbContext db, TeamAccess access, CancellationToken ct)
    {
        await access.RequireTaskAsync(taskId, TeamLevel.Member, ct);
        var task = await db.Tasks.AsNoTracking().Where(t => t.Id == taskId).Select(Projections.ToTask).SingleAsync(ct);
        ETags.Set(http, task.Version);
        if (ETags.IsNotModified(http.Request.Headers.IfNoneMatch.FirstOrDefault(), task.Version))
        {
            return Results.StatusCode(StatusCodes.Status304NotModified);
        }
        return Results.Ok(task);
    }

    // POST /v1/projects/{projectId}/tasks (any member): an archived project accepts no new tasks.
    private static async Task<IResult> CreateAsync(Guid projectId, HttpContext http, TasksDbContext db, CurrentUser user,
        TeamAccess access, CancellationToken ct)
    {
        var request = await Bodies.ReadAsync<CreateTaskRequest>(http);
        new Validator()
            .Check(TaskRules.IsTitle(request.Title), "/title", "must be between 1 and 200 characters")
            .Check(request.Description is null || TaskRules.IsDescription(request.Description), "/description",
                "must be at most 10000 characters")
            .Check(request.Priority is null || TaskRules.Priorities.Contains(request.Priority), "/priority",
                "must be low, medium, high or urgent")
            .ThrowIfInvalid();
        var teamId = await access.RequireProjectAsync(projectId, TeamLevel.Member, ct);
        if (await db.Projects.AnyAsync(p => p.Id == projectId && p.Archived, ct))
        {
            throw ProblemException.Conflict("The project is archived.", "project_archived");
        }
        await access.EnsureAssigneeAsync(teamId, request.AssigneeId, ct);
        var (task, replayed) = await Idempotency.RunAsync(db, http, user.Id, http.Key(), request, async () =>
        {
            var entity = new TaskItem
            {
                ProjectId = projectId,
                Title = request.Title.Trim(),
                Description = request.Description ?? "",
                Priority = request.Priority ?? "medium",
                AssigneeId = request.AssigneeId,
                DueDate = request.DueDate,
                CreatedBy = user.Id,
            };
            db.Tasks.Add(entity);
            await db.SaveChangesAsync(ct);
            if (entity.AssigneeId is { } assignee)
            {
                db.Emit("task.assigned", new TaskAssigned(entity.Id, projectId, teamId, entity.Title, assignee, user.Id));
            }
            return await db.Tasks.AsNoTracking().Where(t => t.Id == entity.Id).Select(Projections.ToTask).SingleAsync(ct);
        }, ct);
        ResponseHeaders.Created(http, $"/v1/tasks/{task.Id}", task.Version, replayed);
        return Results.Json(task, statusCode: StatusCodes.Status201Created);
    }

    // PATCH /v1/tasks/{taskId} (any member): JSON Merge Patch. A field that is absent stays; null clears assigneeId and dueDate.
    // If-Match is checked twice: against the row we just read (a clear 412) and again by the UPDATE itself (version = expected).
    private static async Task<IResult> UpdateAsync(Guid taskId, HttpContext http, TasksDbContext db, CurrentUser user,
        TeamAccess access, CancellationToken ct)
    {
        var teamId = await access.RequireTaskAsync(taskId, TeamLevel.Member, ct);
        var expected = ETags.RequireIfMatch(http.Request.Headers.IfMatch.FirstOrDefault());
        var request = await Bodies.ReadAsync<UpdateTaskRequest>(http);
        new Validator()
            .Check(request.Title.IsSet || request.Description.IsSet || request.Status.IsSet || request.Priority.IsSet
                   || request.AssigneeId.IsSet || request.DueDate.IsSet, "", "send at least one field to change")
            .Check(!request.Title.IsSet || TaskRules.IsTitle(request.Title.Value), "/title", "must be between 1 and 200 characters")
            .Check(!request.Description.IsSet || TaskRules.IsDescription(request.Description.Value), "/description",
                "must be at most 10000 characters")
            .Check(!request.Status.IsSet || (request.Status.Value is not null && TaskRules.Statuses.Contains(request.Status.Value)),
                "/status", "must be todo, in_progress, blocked, done or cancelled")
            .Check(!request.Priority.IsSet || (request.Priority.Value is not null && TaskRules.Priorities.Contains(request.Priority.Value)),
                "/priority", "must be low, medium, high or urgent")
            .ThrowIfInvalid();
        if (request.AssigneeId.IsSet)
        {
            await access.EnsureAssigneeAsync(teamId, request.AssigneeId.Value, ct);
        }
        var updated = await db.WriteAsync(user.Id, async () =>
        {
            var task = await db.Tasks.SingleAsync(t => t.Id == taskId, ct);
            ETags.EnsureCurrent(task.Version, expected, "task");
            var previousAssignee = task.AssigneeId;
            if (request.Title.IsSet)
            {
                task.Title = request.Title.Value!.Trim();
            }
            if (request.Description.IsSet)
            {
                task.Description = request.Description.Value!;
            }
            if (request.Status.IsSet)
            {
                task.Status = request.Status.Value!;
            }
            if (request.Priority.IsSet)
            {
                task.Priority = request.Priority.Value!;
            }
            if (request.AssigneeId.IsSet)
            {
                task.AssigneeId = request.AssigneeId.Value;
            }
            if (request.DueDate.IsSet)
            {
                task.DueDate = request.DueDate.Value;
            }
            await db.SaveChangesAsync(ct);
            if (task.AssigneeId is { } assignee && assignee != previousAssignee)
            {
                db.Emit("task.assigned", new TaskAssigned(task.Id, task.ProjectId, teamId, task.Title, assignee, user.Id));
            }
            return await db.Tasks.AsNoTracking().Where(t => t.Id == taskId).Select(Projections.ToTask).SingleAsync(ct);
        }, ct);
        ETags.Set(http, updated.Version);
        return Results.Ok(updated);
    }

    // DELETE /v1/tasks/{taskId} (lead or admin): If-Match is optional here; when sent, the DELETE itself checks the version.
    private static async Task<IResult> DeleteAsync(Guid taskId, HttpContext http, TasksDbContext db, CurrentUser user,
        TeamAccess access, CancellationToken ct)
    {
        await access.RequireTaskAsync(taskId, TeamLevel.Lead, ct);
        var ifMatch = http.Request.Headers.IfMatch.FirstOrDefault();
        int? expected = ifMatch is null ? null : ETags.RequireIfMatch(ifMatch);
        var deleted = await db.WriteAsync(user.Id, () => db.Tasks
            .Where(t => t.Id == taskId && (expected == null || t.Version == expected))
            .ExecuteDeleteAsync(ct), ct);
        if (deleted == 0)
        {
            throw expected is null
                ? ProblemException.NotFound("Task")
                : ProblemException.PreconditionFailed("The task changed since you read it.");
        }
        return Results.NoContent();
    }

    // POST /v1/tasks/{taskId}/complete (any member): the stored function locks the row, checks the version and the rules.
    private static async Task<IResult> CompleteAsync(Guid taskId, HttpContext http, TasksDbContext db, CurrentUser user,
        TeamAccess access, CancellationToken ct)
    {
        var teamId = await access.RequireTaskAsync(taskId, TeamLevel.Member, ct);
        var expected = ETags.RequireIfMatch(http.Request.Headers.IfMatch.FirstOrDefault());
        var task = await db.WriteAsync(user.Id, async () =>
        {
            var wasDone = await db.Tasks.AsNoTracking().Where(t => t.Id == taskId).Select(t => t.Status == "done").SingleAsync(ct);
            await db.Tasks.FromSql($"SELECT * FROM complete_task({taskId}, {user.Id}, {expected})").AsNoTracking().ToListAsync(ct);
            var dto = await db.Tasks.AsNoTracking().Where(t => t.Id == taskId).Select(Projections.ToTask).SingleAsync(ct);
            if (!wasDone)
            {
                db.Emit("task.completed", new TaskCompleted(dto.Id, dto.ProjectId, teamId, dto.Title, user.Id, dto.CreatedBy));
            }
            return dto;
        }, ct);
        ETags.Set(http, task.Version);
        return Results.Ok(task);
    }

    // POST /v1/tasks/{taskId}/reassign (lead or admin): the stored function also checks the new assignee is in the team.
    private static async Task<IResult> ReassignAsync(Guid taskId, HttpContext http, TasksDbContext db, CurrentUser user,
        TeamAccess access, CancellationToken ct)
    {
        var teamId = await access.RequireTaskAsync(taskId, TeamLevel.Lead, ct);
        var expected = ETags.RequireIfMatch(http.Request.Headers.IfMatch.FirstOrDefault());
        var request = await Bodies.ReadAsync<ReassignRequest>(http);
        new Validator().Check(request.AssigneeId.IsSet, "/assigneeId", "is required; send null to unassign").ThrowIfInvalid();
        // Refreshes the local membership copy first, so the stored function (which reads the copy) sees a member added a moment ago.
        await access.EnsureAssigneeAsync(teamId, request.AssigneeId.Value, ct);
        var task = await db.WriteAsync(user.Id, async () =>
        {
            await db.Tasks.FromSql($"SELECT * FROM reassign_task({taskId}, {request.AssigneeId.Value}::uuid, {user.Id}, {expected})")
                .AsNoTracking().ToListAsync(ct);
            var dto = await db.Tasks.AsNoTracking().Where(t => t.Id == taskId).Select(Projections.ToTask).SingleAsync(ct);
            if (dto.AssigneeId is { } assignee)
            {
                db.Emit("task.assigned", new TaskAssigned(dto.Id, dto.ProjectId, teamId, dto.Title, assignee, user.Id));
            }
            return dto;
        }, ct);
        ETags.Set(http, task.Version);
        return Results.Ok(task);
    }
}

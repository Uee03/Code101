using System.Text.RegularExpressions;
using Code101.Kit;
using Code101.TasksService.Access;
using Code101.TasksService.Data;
using Microsoft.EntityFrameworkCore;

namespace Code101.TasksService.Endpoints;

public sealed record ListProjectsQuery(bool? Archived, string? Sort, int? Limit, string? Cursor);

public sealed class CreateProjectRequest
{
    public string Key { get; set; } = "";
    public string Name { get; set; } = "";
    public string? Description { get; set; }
}

public sealed class UpdateProjectRequest
{
    public Optional<string> Name { get; set; }
    public Optional<string> Description { get; set; }
    public Optional<bool?> Archived { get; set; }
}

public static partial class ProjectEndpoints
{
    public static IEndpointRouteBuilder MapProjects(this IEndpointRouteBuilder app)
    {
        var inTeam = app.MapGroup("/v1/teams/{teamId}/projects");
        inTeam.MapGet("", ListAsync).RequireAuthorization(AccessPolicies.Read);
        inTeam.MapPost("", CreateAsync).RequireAuthorization(AccessPolicies.Write);

        var projects = app.MapGroup("/v1/projects");
        projects.MapGet("/{projectId}", GetAsync).RequireAuthorization(AccessPolicies.Read);
        projects.MapPatch("/{projectId}", UpdateAsync).RequireAuthorization(AccessPolicies.Write);
        projects.MapDelete("/{projectId}", DeleteAsync).RequireAuthorization(AccessPolicies.Write);
        return app;
    }

    [GeneratedRegex("^[A-Z][A-Z0-9]{1,9}$")]
    private static partial Regex KeyPattern();

    // GET /v1/teams/{teamId}/projects: archived projects are hidden unless archived=true.
    private static async Task<IResult> ListAsync(Guid teamId, [AsParameters] ListProjectsQuery q, TasksDbContext db,
        TeamAccess access, CancellationToken ct)
    {
        var limit = Paging.CheckLimit(q.Limit);
        var descending = Paging.CheckSort(q.Sort) == "-createdAt";
        await access.RequireTeamAsync(teamId, TeamLevel.Member, ct);
        var archived = q.Archived ?? false;
        var ordered = db.Projects.AsNoTracking()
            .Where(p => p.TeamId == teamId && p.Archived == archived && p.HeldAt == null)
            .AfterCreatedCursor(q.Cursor, descending)
            .OrderByCreated(descending);
        var page = await Paging.ToPageAsync(ordered.Select(Projections.ToProject), limit,
            p => Paging.CreatedCursor(p.CreatedAt, p.Id), ct);
        return Results.Ok(page);
    }

    // POST /v1/teams/{teamId}/projects (lead or admin): a duplicate key in the team is a 409 from the unique constraint.
    private static async Task<IResult> CreateAsync(Guid teamId, HttpContext http, TasksDbContext db, CurrentUser user,
        TeamAccess access, CancellationToken ct)
    {
        var request = await Bodies.ReadAsync<CreateProjectRequest>(http);
        new Validator()
            .Check(KeyPattern().IsMatch(request.Key), "/key", "must be 2 to 10 characters: A to Z first, then A to Z or 0 to 9")
            .Check(request.Name.Trim().Length is >= 1 and <= 120, "/name", "must be between 1 and 120 characters")
            .Check(request.Description is null || request.Description.Length <= 2000, "/description", "must be at most 2000 characters")
            .ThrowIfInvalid();
        await access.RequireTeamAsync(teamId, TeamLevel.Lead, ct);
        var (project, replayed) = await Idempotency.RunAsync(db, http, user.Id, http.Key(), request, async () =>
        {
            var entity = new Project
            {
                TeamId = teamId,
                Key = request.Key,
                Name = request.Name.Trim(),
                Description = request.Description ?? "",
                CreatedBy = user.Id,
            };
            db.Projects.Add(entity);
            await db.SaveChangesAsync(ct);
            return await db.Projects.AsNoTracking().Where(p => p.Id == entity.Id).Select(Projections.ToProject).SingleAsync(ct);
        }, ct);
        ResponseHeaders.Created(http, $"/v1/projects/{project.Id}", project.Version, replayed);
        return Results.Json(project, statusCode: StatusCodes.Status201Created);
    }

    // GET /v1/projects/{projectId}: a project of one of the caller's teams, with its ETag.
    private static async Task<IResult> GetAsync(Guid projectId, HttpContext http, TasksDbContext db, TeamAccess access, CancellationToken ct)
    {
        await access.RequireProjectAsync(projectId, TeamLevel.Member, ct);
        var project = await db.Projects.AsNoTracking().Where(p => p.Id == projectId).Select(Projections.ToProject).SingleAsync(ct);
        ETags.Set(http, project.Version);
        return Results.Ok(project);
    }

    // PATCH /v1/projects/{projectId} (lead or admin): rename, describe, archive or restore; guarded by If-Match.
    private static async Task<IResult> UpdateAsync(Guid projectId, HttpContext http, TasksDbContext db, CurrentUser user,
        TeamAccess access, CancellationToken ct)
    {
        await access.RequireProjectAsync(projectId, TeamLevel.Lead, ct);
        var expected = ETags.RequireIfMatch(http.Request.Headers.IfMatch.FirstOrDefault());
        var request = await Bodies.ReadAsync<UpdateProjectRequest>(http);
        new Validator()
            .Check(request.Name.IsSet || request.Description.IsSet || request.Archived.IsSet, "",
                "send at least one of name, description and archived")
            .Check(!request.Name.IsSet || request.Name.Value is { } n && n.Trim().Length is >= 1 and <= 120, "/name",
                "must be between 1 and 120 characters")
            .Check(!request.Description.IsSet || request.Description.Value is { Length: <= 2000 }, "/description",
                "must be at most 2000 characters")
            .Check(!request.Archived.IsSet || request.Archived.Value is not null, "/archived", "must be true or false")
            .ThrowIfInvalid();
        var updated = await db.WriteAsync(user.Id, async () =>
        {
            var project = await db.Projects.SingleAsync(p => p.Id == projectId, ct);
            ETags.EnsureCurrent(project.Version, expected, "project");
            if (request.Name.IsSet)
            {
                project.Name = request.Name.Value!.Trim();
            }
            if (request.Description.IsSet)
            {
                project.Description = request.Description.Value!;
            }
            if (request.Archived.IsSet)
            {
                project.Archived = request.Archived.Value!.Value;
            }
            await db.SaveChangesAsync(ct);
            return await db.Projects.AsNoTracking().Where(p => p.Id == projectId).Select(Projections.ToProject).SingleAsync(ct);
        }, ct);
        ETags.Set(http, updated.Version);
        return Results.Ok(updated);
    }

    // DELETE /v1/projects/{projectId} (lead or admin): the database cascades to the project's tasks and comments.
    private static async Task<IResult> DeleteAsync(Guid projectId, TasksDbContext db, CurrentUser user, TeamAccess access, CancellationToken ct)
    {
        await access.RequireProjectAsync(projectId, TeamLevel.Lead, ct);
        await db.WriteAsync(user.Id, () => db.Projects.Where(p => p.Id == projectId).ExecuteDeleteAsync(ct), ct);
        return Results.NoContent();
    }
}

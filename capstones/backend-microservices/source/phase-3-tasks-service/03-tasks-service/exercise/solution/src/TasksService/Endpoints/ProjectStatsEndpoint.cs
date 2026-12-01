using Code101.Kit;
using Code101.TasksService.Access;
using Code101.TasksService.Data;
using Microsoft.EntityFrameworkCore;

namespace Code101.TasksService.Endpoints;

// An additive endpoint: GET /v1/projects/{projectId}/stats (the gateway route /v1/projects/{**rest} already forwards it).
public sealed record ProjectStatsDto(Guid ProjectId, Dictionary<string, int> ByStatus, int Overdue);

public static class ProjectStatsEndpoint
{
    public static IEndpointRouteBuilder MapProjectStats(this IEndpointRouteBuilder app)
    {
        app.MapGet("/v1/projects/{projectId}/stats", HandleAsync).RequireAuthorization(AccessPolicies.Read);
        return app;
    }

    private static async Task<IResult> HandleAsync(Guid projectId, TasksDbContext db, TeamAccess access, CancellationToken ct)
    {
        await access.RequireProjectAsync(projectId, TeamLevel.Member, ct);
        var tasks = db.Tasks.AsNoTracking().Where(t => t.ProjectId == projectId);
        var byStatus = await tasks.GroupBy(t => t.Status)
            .Select(g => new { Status = g.Key, Count = g.Count() })
            .ToDictionaryAsync(row => row.Status, row => row.Count, ct);
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var overdue = await tasks.CountAsync(t => t.DueDate < today && t.Status != "done" && t.Status != "cancelled", ct);
        return Results.Ok(new ProjectStatsDto(projectId, byStatus, overdue));
    }
}

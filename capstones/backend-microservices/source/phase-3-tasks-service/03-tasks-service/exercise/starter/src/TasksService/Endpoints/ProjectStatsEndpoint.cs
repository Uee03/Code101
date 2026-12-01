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
        // TODO 1: only members of the project's team may see the numbers (404 for others). TeamAccess has a method for projects.
        // TODO 2: count the project's tasks per status. Hint: GroupBy(t => t.Status) and a Select with Count().
        // TODO 3 (rung 2): also count the overdue tasks: a due date before today and a status that is not "done" or "cancelled".
        throw new NotImplementedException();
    }
}

using Code101.Kit;
using Code101.TeamsService.Access;
using Code101.TeamsService.Data;
using Microsoft.EntityFrameworkCore;

namespace Code101.TeamsService.Endpoints;

// An additive endpoint (the contract allows new endpoints inside /v1): GET /v1/teams/{teamId}/stats.
public sealed record TeamStatsDto(Guid TeamId, int Members, int Leads, DateTimeOffset? LastJoinedAt);

public static class TeamStatsEndpoint
{
    public static IEndpointRouteBuilder MapTeamStats(this IEndpointRouteBuilder app)
    {
        app.MapGet("/v1/teams/{teamId}/stats", HandleAsync).RequireAuthorization(AccessPolicies.Read);
        return app;
    }

    private static async Task<IResult> HandleAsync(Guid teamId, TeamsDbContext db, TeamAccess access, CancellationToken ct)
    {
        await access.RequireTeamAsync(teamId, TeamLevel.Member, ct);
        var members = db.TeamMembers.AsNoTracking().Where(m => m.TeamId == teamId);
        var count = await members.CountAsync(ct);
        var leads = await members.CountAsync(m => m.Role == "lead", ct);
        var lastJoined = await members.MaxAsync(m => (DateTimeOffset?)m.JoinedAt, ct);
        return Results.Ok(new TeamStatsDto(teamId, count, leads, lastJoined));
    }
}

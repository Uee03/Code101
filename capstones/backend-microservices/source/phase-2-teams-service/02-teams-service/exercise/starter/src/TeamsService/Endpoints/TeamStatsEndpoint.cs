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
        // TODO 1: a non-member must get 404, a member the numbers. TeamAccess already knows how: call it first.
        // TODO 2: count all members of the team and, separately, the members whose role is "lead".
        // TODO 3 (rung 2): also return the time the newest member joined (null when the team has no members).
        throw new NotImplementedException();
    }
}

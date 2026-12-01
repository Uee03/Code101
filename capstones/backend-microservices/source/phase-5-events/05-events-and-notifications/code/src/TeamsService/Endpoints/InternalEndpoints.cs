using Code101.Kit;
using Code101.TeamsService.Data;
using Microsoft.EntityFrameworkCore;

namespace Code101.TeamsService.Endpoints;

public static class InternalEndpoints
{
    // GET /internal/teams/{teamId}/members/{userId}: not routed by the gateway, so it is reachable only from inside the Docker network.
    // tasks-service calls it when its own copy of the membership data does not know a team or a member (ADR-09).
    // Answer: 200 with the user's role in the team (null when the user is not a member), or 404 when the team does not exist.
    public static IEndpointRouteBuilder MapInternal(this IEndpointRouteBuilder app)
    {
        app.MapGet("/internal/teams/{teamId}/members/{userId}", async (Guid teamId, Guid userId, TeamsDbContext db, CancellationToken ct) =>
        {
            var teamName = await db.Teams.AsNoTracking().Visible()
                               .Where(t => t.Id == teamId)
                               .Select(t => t.Name)
                               .SingleOrDefaultAsync(ct)
                           ?? throw ProblemException.NotFound("Team");
            var role = await db.TeamMembers.AsNoTracking()
                .Where(m => m.TeamId == teamId && m.UserId == userId)
                .Select(m => m.Role)
                .FirstOrDefaultAsync(ct);
            return Results.Ok(new MembershipReply(teamId, teamName, userId, role));
        }).RequireAuthorization(AccessPolicies.Read);
        return app;
    }
}

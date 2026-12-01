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

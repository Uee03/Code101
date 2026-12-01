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

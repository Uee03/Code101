using FastEndpoints;
using Microsoft.EntityFrameworkCore;
using TasksTeams.BuildingBlocks.Messaging;
using TasksTeams.BuildingBlocks.Problems;
using TasksTeams.Identity.Contracts;
using TasksTeams.SharedKernel;
using TasksTeams.Teams.Contracts;
using TasksTeams.Teams.Data;

namespace TasksTeams.Teams.Endpoints;

internal sealed class RemoveMemberRequest
{
    public Guid TeamId { get; set; }
    public Guid UserId { get; set; }
}

// DELETE /v1/teams/{teamId}/members/{userId} (lead or admin): the last lead of a team cannot be removed.
internal sealed class RemoveMemberEndpoint(TeamsDbContext db, ICurrentUser user, TeamGuard guard) : Endpoint<RemoveMemberRequest>
{
    public override void Configure()
    {
        Delete("/v1/teams/{teamId}/members/{userId}");
        Policies(AccessPolicies.Write);
    }

    public override async Task HandleAsync(RemoveMemberRequest req, CancellationToken ct)
    {
        await guard.RequireAsync(req.TeamId, TeamLevel.Lead, ct);
        var member = await db.Members.SingleOrDefaultAsync(m => m.TeamId == req.TeamId && m.UserId == req.UserId, ct)
                     ?? throw ProblemException.NotFound("Member");
        if (member.Role == "lead"
            && !await db.Members.AnyAsync(m => m.TeamId == req.TeamId && m.Role == "lead" && m.UserId != req.UserId, ct))
        {
            throw ProblemException.Conflict("A team needs at least one lead.", "last_lead");
        }
        db.Members.Remove(member);
        db.Publish(EntityChanged.Create("member", req.UserId, AuditActions.Delete, user.Id, new { teamId = req.TeamId, role = member.Role }));
        await db.SaveChangesAsync(ct);
        await Send.NoContentAsync(ct);
    }
}

using FastEndpoints;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using TasksTeams.BuildingBlocks.Messaging;
using TasksTeams.BuildingBlocks.Problems;
using TasksTeams.Identity.Contracts;
using TasksTeams.SharedKernel;
using TasksTeams.Teams.Contracts;
using TasksTeams.Teams.Data;

namespace TasksTeams.Teams.Endpoints;

internal sealed class PutMemberRequest
{
    public Guid TeamId { get; set; }

    public Guid UserId { get; set; }

    public string Role { get; set; } = "";
}

internal sealed class PutMemberValidator : Validator<PutMemberRequest>
{
    public PutMemberValidator()
    {
        RuleFor(x => x.Role).Must(role => role is "lead" or "member").WithMessage("must be lead or member");
    }
}

// PUT /v1/teams/{teamId}/members/{userId} (lead or admin): adds the member (201) or changes the role (200).
internal sealed class PutMemberEndpoint(TeamsDbContext db, ICurrentUser user, TeamGuard guard, IIdentityApi identity)
    : Endpoint<PutMemberRequest, MemberDto>
{
    public override void Configure()
    {
        Put("/v1/teams/{teamId}/members/{userId}");
        Policies(AccessPolicies.Write);
    }

    public override async Task HandleAsync(PutMemberRequest req, CancellationToken ct)
    {
        await guard.RequireAsync(req.TeamId, TeamLevel.Lead, ct);
        var profiles = await identity.GetUsersAsync([req.UserId], ct);
        if (!profiles.TryGetValue(req.UserId, out var profile))
        {
            throw ProblemException.NotFound("User");
        }
        var member = await db.Members.SingleOrDefaultAsync(m => m.TeamId == req.TeamId && m.UserId == req.UserId, ct);
        var added = member is null;
        if (member is null)
        {
            member = new TeamMember { TeamId = req.TeamId, UserId = req.UserId, Role = req.Role };
            db.Members.Add(member);
            db.Publish(EntityChanged.Create("member", req.UserId, AuditActions.Create, user.Id, new { teamId = req.TeamId, role = req.Role }));
        }
        else
        {
            if (member.Role == "lead" && req.Role != "lead" && !await HasAnotherLeadAsync(req.TeamId, req.UserId, ct))
            {
                throw ProblemException.Conflict("A team needs at least one lead.", "last_lead");
            }
            member.Role = req.Role;
            if (db.HasChanges(member))
            {
                db.Publish(EntityChanged.Create("member", req.UserId, AuditActions.Update, user.Id, new { teamId = req.TeamId, role = req.Role }));
            }
        }
        await db.SaveChangesAsync(ct);
        var dto = new MemberDto(req.UserId, profile.Username, profile.DisplayName, member.Role, member.JoinedAt);
        await Send.ResponseAsync(dto, added ? StatusCodes.Status201Created : StatusCodes.Status200OK, ct);
    }

    private Task<bool> HasAnotherLeadAsync(Guid teamId, Guid userId, CancellationToken ct) =>
        db.Members.AnyAsync(m => m.TeamId == teamId && m.Role == "lead" && m.UserId != userId, ct);
}

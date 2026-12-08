using FastEndpoints;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using TasksTeams.BuildingBlocks.Data;
using TasksTeams.BuildingBlocks.Http;
using TasksTeams.BuildingBlocks.Messaging;
using TasksTeams.BuildingBlocks.Problems;
using TasksTeams.Identity.Contracts;
using TasksTeams.SharedKernel;
using TasksTeams.Teams.Data;

namespace TasksTeams.Teams.Endpoints;

internal sealed class CreateTeamRequest
{
    public string Name { get; set; } = "";
    public string? Description { get; set; }
    public Guid? LeadUserId { get; set; }

    [FromHeader("Idempotency-Key", IsRequired = false)]
    public string? IdempotencyKey { get; set; }
}

internal sealed class CreateTeamValidator : Validator<CreateTeamRequest>
{
    public CreateTeamValidator()
    {
        RuleFor(x => x.Name)
            .Must(name => name.Trim().Length is >= 1 and <= 80)
            .WithMessage("must be between 1 and 80 characters");
        RuleFor(x => x.Description)
            .MaximumLength(500)
            .WithMessage("must be at most 500 characters");
    }
}

// POST /v1/teams (admin): the team and its first lead are written together, with the audit events, in one transaction.
internal sealed class CreateTeamEndpoint(TeamsDbContext db, ICurrentUser user, IIdentityApi identity)
    : Endpoint<CreateTeamRequest, TeamDto>
{
    public override void Configure()
    {
        Post("/v1/teams");
        Policies(AccessPolicies.AdminWrite);
    }

    public override async Task HandleAsync(CreateTeamRequest req, CancellationToken ct)
    {
        // The platform schema had a foreign key to users. Across modules there is no such thing: we ask the Identity contract.
        var leadId = req.LeadUserId ?? user.Id;
        if (!await identity.ExistsAsync(leadId, ct))
        {
            throw ProblemException.Unprocessable("The lead user does not exist.");
        }
        var (team, replayed) = await TasksTeams.BuildingBlocks.Data.Idempotency.RunAsync(db, user.Id, HttpContext, req.IdempotencyKey, req, async () =>
        {
            var entity = new Team { Name = req.Name.Trim(), Description = req.Description ?? "", CreatedBy = user.Id };
            entity.Members.Add(new TeamMember { UserId = leadId, Role = "lead" });
            db.Teams.Add(entity);
            db.Publish(EntityChanged.Create("team", entity.Id, AuditActions.Create, user.Id, new { name = entity.Name }));
            db.Publish(EntityChanged.Create("member", leadId, AuditActions.Create, user.Id, new { teamId = entity.Id, role = "lead" }));
            await db.SaveChangesAsync(ct);
            return await db.Teams.AsNoTracking().Where(t => t.Id == entity.Id).Select(TeamProjections.ToTeam).SingleAsync(ct);
        }, ct);
        ResponseHeaders.Created(HttpContext, $"/v1/teams/{team.Id}", team.Version, replayed);
        await Send.ResponseAsync(team, StatusCodes.Status201Created, ct);
    }
}

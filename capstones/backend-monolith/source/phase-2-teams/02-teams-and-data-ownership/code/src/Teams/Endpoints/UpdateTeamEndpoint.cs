using FastEndpoints;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using TasksTeams.BuildingBlocks.Data;
using TasksTeams.BuildingBlocks.Http;
using TasksTeams.BuildingBlocks.Messaging;
using TasksTeams.Identity.Contracts;
using TasksTeams.SharedKernel;
using TasksTeams.Teams.Contracts;
using TasksTeams.Teams.Data;

namespace TasksTeams.Teams.Endpoints;

internal sealed class UpdateTeamRequest
{
    public Guid TeamId { get; set; }

    [FromHeader("If-Match", IsRequired = false)]
    public string? IfMatch { get; set; }

    public Optional<string> Name { get; set; }
    public Optional<string> Description { get; set; }
}

internal sealed class UpdateTeamValidator : Validator<UpdateTeamRequest>
{
    public UpdateTeamValidator()
    {
        RuleFor(x => x).Must(x => x.Name.IsSet || x.Description.IsSet)
            .WithMessage("send at least one of name and description");
        When(x => x.Name.IsSet, () => RuleFor(x => x.Name.Value)
            .Must(name => name is not null && name.Trim().Length is >= 1 and <= 80)
            .OverridePropertyName("Name").WithMessage("must be between 1 and 80 characters"));
        When(x => x.Description.IsSet, () => RuleFor(x => x.Description.Value)
            .Must(text => text is not null && text.Length <= 500)
            .OverridePropertyName("Description").WithMessage("must be at most 500 characters"));
    }
}

// PATCH /v1/teams/{teamId} (lead or admin): JSON Merge Patch guarded by If-Match.
internal sealed class UpdateTeamEndpoint(TeamsDbContext db, ICurrentUser user, TeamGuard guard)
    : Endpoint<UpdateTeamRequest, TeamDto>
{
    public override void Configure()
    {
        Patch("/v1/teams/{teamId}");
        Policies(AccessPolicies.Write);
    }

    public override async Task HandleAsync(UpdateTeamRequest req, CancellationToken ct)
    {
        await guard.RequireAsync(req.TeamId, TeamLevel.Lead, ct);
        var expected = ETags.RequireIfMatch(req.IfMatch);
        var team = await db.Teams.SingleAsync(t => t.Id == req.TeamId, ct);
        ETags.EnsureCurrent(team.Version, expected, "team");
        var changes = new Dictionary<string, object?>();
        if (req.Name.IsSet)
        {
            team.Name = req.Name.Value!.Trim();
            changes["name"] = team.Name;
        }
        if (req.Description.IsSet)
        {
            team.Description = req.Description.Value!;
            changes["description"] = team.Description;
        }
        if (db.HasChanges(team))
        {
            db.Publish(EntityChanged.Create("team", team.Id, AuditActions.Update, user.Id, changes));
        }
        await db.SaveChangesAsync(ct);
        var updated = await db.Teams.AsNoTracking().Where(t => t.Id == req.TeamId).Select(TeamProjections.ToTeam).SingleAsync(ct);
        ETags.Set(HttpContext, updated.Version);
        await Send.OkAsync(updated, ct);
    }
}

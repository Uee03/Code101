using FastEndpoints;
using TasksTeams.BuildingBlocks.Problems;
using TasksTeams.Identity.Contracts;
using TasksTeams.Teams.Contracts;

namespace TasksTeams.Host.Endpoints;

public sealed record MeTeamDto(Guid TeamId, string Name, string Role);

public sealed record MeDto(
    Guid Id,
    string Username,
    string Email,
    string DisplayName,
    IReadOnlyList<string> Roles,
    IReadOnlyList<string> Scopes,
    IReadOnlyList<MeTeamDto> Teams);

// GET /v1/me: who is calling, with the roles and scopes of the token and the teams the user belongs to.
// It needs facts from two modules, so it lives in the Host: a composition endpoint, built only from contracts.
public sealed class MeEndpoint(ICurrentUser user, IIdentityApi identity, ITeamsApi teams) : EndpointWithoutRequest<MeDto>
{
    public override void Configure()
    {
        Get("/v1/me");
        Policies(AccessPolicies.Read);
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        var profile = await identity.GetProfileAsync(user.Id, ct) ?? throw ProblemException.NotFound("User");
        var memberships = await teams.GetTeamsOfUserAsync(user.Id, ct);
        var roles = user.Roles.Where(role => role is "admin" or "member").Order().ToList();
        await Send.OkAsync(
            new MeDto(user.Id, profile.Username, profile.Email, profile.DisplayName, roles, user.Scopes.Order().ToList(),
                memberships.Select(t => new MeTeamDto(t.TeamId, t.Name, t.Role)).ToList()), ct);
    }
}

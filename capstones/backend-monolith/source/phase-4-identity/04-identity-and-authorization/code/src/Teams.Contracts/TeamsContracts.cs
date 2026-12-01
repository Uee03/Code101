using TasksTeams.SharedKernel;

namespace TasksTeams.Teams.Contracts;

public enum TeamLevel
{
    Member,
    Lead,
}

public enum AccessDecision
{
    Allowed,
    NotFound,
    Forbidden,
}

// The facts about one user and one team. Role is null when the user is not a member.
public sealed record TeamAccessInfo(bool Exists, string? Role)
{
    // The one rule for object-level access, shared by every module. A user who cannot see a team gets NotFound for
    // everything in it, so ids cannot be probed; a member who may see it but not change it gets Forbidden. Admins may do everything.
    public AccessDecision Decide(bool isAdmin, TeamLevel level)
    {
        if (!Exists || (Role is null && !isAdmin))
        {
            return AccessDecision.NotFound;
        }
        return level == TeamLevel.Lead && !isAdmin && Role != "lead" ? AccessDecision.Forbidden : AccessDecision.Allowed;
    }
}

public sealed record UserTeam(Guid TeamId, string Name, string Role);

// What other modules may ask the Teams module. Two questions, both read-only.
public interface ITeamsApi
{
    Task<TeamAccessInfo> GetAccessAsync(Guid teamId, Guid userId, CancellationToken ct);

    Task<IReadOnlyList<UserTeam>> GetTeamsOfUserAsync(Guid userId, CancellationToken ct);
}

[IntegrationEvent("teams.team-deleted.v1")]
public sealed record TeamDeleted(Guid TeamId, Guid? ActorId) : IIntegrationEvent;

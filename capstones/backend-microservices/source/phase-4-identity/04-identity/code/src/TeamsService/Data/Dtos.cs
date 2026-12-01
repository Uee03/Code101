using System.Linq.Expressions;

namespace Code101.TeamsService.Data;

public sealed record UserSummaryDto(Guid Id, string Username, string DisplayName);

public sealed record MemberDto(Guid UserId, string Username, string DisplayName, string Role, DateTimeOffset JoinedAt);

public sealed record TeamDto(
    Guid Id,
    string Name,
    string Description,
    int MemberCount,
    Guid CreatedBy,
    int Version,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);

public sealed record MeTeamDto(Guid TeamId, string Name, string Role);

public sealed record MeDto(
    Guid Id,
    string Username,
    string Email,
    string DisplayName,
    IReadOnlyList<string> Roles,
    IReadOnlyList<string> Scopes,
    IReadOnlyList<MeTeamDto> Teams);

// The answer of the internal membership call (not part of the public contract).
public sealed record MembershipReply(Guid TeamId, string TeamName, Guid UserId, string? Role);

// Entity to DTO mappings written as expression trees, so EF Core turns them into a SELECT of just those columns.
public static class Projections
{
    public static readonly Expression<Func<Team, TeamDto>> ToTeam = t =>
        new TeamDto(t.Id, t.Name, t.Description, t.Members.Count, t.CreatedBy, t.Version, t.CreatedAt, t.UpdatedAt);

    public static readonly Expression<Func<TeamMember, MemberDto>> ToMember = m =>
        new MemberDto(m.UserId, m.User!.Username, m.User.DisplayName, m.Role, m.JoinedAt);

    public static readonly Expression<Func<User, UserSummaryDto>> ToUser = u =>
        new UserSummaryDto(u.Id, u.Username, u.DisplayName);
}

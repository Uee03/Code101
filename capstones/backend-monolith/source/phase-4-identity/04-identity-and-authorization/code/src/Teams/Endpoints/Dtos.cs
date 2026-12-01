using System.Linq.Expressions;
using TasksTeams.Teams.Data;

namespace TasksTeams.Teams.Endpoints;

internal sealed record TeamDto(
    Guid Id,
    string Name,
    string Description,
    int MemberCount,
    Guid CreatedBy,
    int Version,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);

internal sealed record MemberDto(Guid UserId, string Username, string DisplayName, string Role, DateTimeOffset JoinedAt);

// A member row before the user's name is added from the Identity module.
internal sealed record MemberRow(Guid UserId, string Role, DateTimeOffset JoinedAt);

// Requests that carry only an id from the route, or the route id plus the paging query parameters.
internal sealed class TeamIdRequest
{
    public Guid TeamId { get; set; }
}

internal sealed class MemberPageRequest
{
    public Guid TeamId { get; set; }
    public int? Limit { get; set; }
    public string? Cursor { get; set; }
}

// Entity to DTO mapping written as an expression tree, so EF Core turns it into a SELECT of just those columns.
internal static class TeamProjections
{
    public static readonly Expression<Func<Team, TeamDto>> ToTeam = t =>
        new TeamDto(t.Id, t.Name, t.Description, t.Members.Count, t.CreatedBy, t.Version, t.CreatedAt, t.UpdatedAt);
}

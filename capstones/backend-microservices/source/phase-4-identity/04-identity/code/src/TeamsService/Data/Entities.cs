using Code101.Kit;

namespace Code101.TeamsService.Data;

// Plain classes that mirror the tables in db/teams.sql. The database owns the schema; EF Core only maps to it.

public sealed class User
{
    public Guid Id { get; set; }
    public string Username { get; set; } = "";
    public string Email { get; set; } = "";
    public string DisplayName { get; set; } = "";
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}

public sealed class Team : ICreated
{
    public Guid Id { get; set; }
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    public Guid CreatedBy { get; set; }

    // Set while a deletion saga runs (chapter 6): the team is invisible to every read from that moment.
    public DateTimeOffset? DeletingSince { get; set; }
    public int Version { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public List<TeamMember> Members { get; set; } = [];
}

public sealed class TeamMember
{
    public Guid TeamId { get; set; }
    public Guid UserId { get; set; }
    public string Role { get; set; } = "member";
    public DateTimeOffset JoinedAt { get; set; }
    public Team? Team { get; set; }
    public User? User { get; set; }
}

public static class TeamQueries
{
    // A team that is being deleted does not exist for readers.
    public static IQueryable<Team> Visible(this IQueryable<Team> teams) => teams.Where(t => t.DeletingSince == null);
}

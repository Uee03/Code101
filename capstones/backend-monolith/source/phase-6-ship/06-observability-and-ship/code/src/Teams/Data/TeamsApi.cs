using Microsoft.EntityFrameworkCore;
using TasksTeams.Teams.Contracts;

namespace TasksTeams.Teams.Data;

// The implementation of the Teams contract: two read-only questions answered from the schema "teams".
internal sealed class TeamsApi(TeamsDbContext db) : ITeamsApi
{
    public async Task<TeamAccessInfo> GetAccessAsync(Guid teamId, Guid userId, CancellationToken ct)
    {
        var found = await db.Teams.AsNoTracking()
            .Where(t => t.Id == teamId)
            .Select(t => new { Role = t.Members.Where(m => m.UserId == userId).Select(m => m.Role).FirstOrDefault() })
            .SingleOrDefaultAsync(ct);
        return found is null ? new TeamAccessInfo(false, null) : new TeamAccessInfo(true, found.Role);
    }

    public async Task<IReadOnlyList<UserTeam>> GetTeamsOfUserAsync(Guid userId, CancellationToken ct) =>
        await db.Members.AsNoTracking()
            .Where(m => m.UserId == userId)
            .OrderBy(m => m.Team!.Name)
            .Select(m => new UserTeam(m.TeamId, m.Team!.Name, m.Role))
            .ToListAsync(ct);
}

using Code101.Kit;
using Code101.TeamsService.Data;
using Microsoft.EntityFrameworkCore;

namespace Code101.TeamsService.Access;

public enum TeamLevel
{
    Member,
    Lead,
}

// Object-level authorization. A user who cannot see a team gets 404 for everything in it, so ids cannot be probed;
// a member who may see it but not change it gets 403. Admins may do everything. Here the data is local, so one query is enough.
public sealed class TeamAccess(TeamsDbContext db, CurrentUser user)
{
    public async Task RequireTeamAsync(Guid teamId, TeamLevel level, CancellationToken ct)
    {
        var found = await db.Teams.Visible()
            .Where(t => t.Id == teamId)
            .Select(t => new { Role = t.Members.Where(m => m.UserId == user.Id).Select(m => m.Role).FirstOrDefault() })
            .SingleOrDefaultAsync(ct);
        if (found is null || (found.Role is null && !user.IsAdmin))
        {
            throw ProblemException.NotFound("Team");
        }
        if (level == TeamLevel.Lead && !user.IsAdmin && found.Role != "lead")
        {
            throw ProblemException.Forbidden("Only a team lead or an admin can do this.");
        }
    }
}

using Code101.Kit;
using Code101.TasksService.Data;
using Microsoft.EntityFrameworkCore;

namespace Code101.TasksService.Access;

public sealed record TeamStanding(bool TeamExists, string? Role);

// What does tasks-service know about a user in a team? It looks at its own copy first (team_refs, member_refs). Only when the
// copy cannot answer does it ask teams-service, once, and it stores the answer. That is the whole price of not sharing a database.
public sealed class TeamDirectory(TasksDbContext db, TeamsClient teams)
{
    // needMembership: the caller needs to know the user's role (a non-admin caller, or an assignee check).
    // An admin only needs the team to exist, so a missing membership row is not a reason to call teams-service.
    public async Task<TeamStanding> StandingAsync(Guid teamId, Guid userId, bool needMembership, CancellationToken ct)
    {
        var known = await db.TeamRefs.AnyAsync(t => t.TeamId == teamId, ct);
        var role = await db.MemberRefs.Where(m => m.TeamId == teamId && m.UserId == userId)
            .Select(m => m.Role)
            .FirstOrDefaultAsync(ct);
        if (known && (role is not null || !needMembership))
        {
            return new TeamStanding(true, role);
        }

        // A miss: the team is new to us, or the member was added moments ago and the event has not arrived.
        var reply = await teams.GetMembershipAsync(teamId, userId, ct);
        if (reply is null)
        {
            return new TeamStanding(false, null);
        }
        await db.Database.ExecuteSqlAsync($"INSERT INTO team_refs (team_id) VALUES ({teamId}) ON CONFLICT DO NOTHING", ct);
        if (reply.Role is not null)
        {
            await db.Database.ExecuteSqlAsync(
                $"""
                 INSERT INTO member_refs (team_id, user_id, role) VALUES ({teamId}, {userId}, {reply.Role})
                 ON CONFLICT (team_id, user_id) DO UPDATE SET role = EXCLUDED.role
                 """, ct);
        }
        return new TeamStanding(true, reply.Role);
    }
}

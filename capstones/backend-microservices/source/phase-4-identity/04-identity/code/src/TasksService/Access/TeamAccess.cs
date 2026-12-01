using Code101.Kit;
using Code101.TasksService.Data;
using Microsoft.EntityFrameworkCore;

namespace Code101.TasksService.Access;

public enum TeamLevel
{
    Member,
    Lead,
}

// Object-level authorization, as in teams-service, but the facts come from TeamDirectory (a local copy plus a guarded call)
// instead of a local table. A user who cannot see a team gets 404 for everything in it; a member who may see it but not change
// it gets 403. Admins may do everything. Projects that a deletion saga holds do not exist for anyone.
public sealed class TeamAccess(TasksDbContext db, TeamDirectory directory, CurrentUser user)
{
    public async Task RequireTeamAsync(Guid teamId, TeamLevel level, CancellationToken ct, string what = "Team")
    {
        var standing = await directory.StandingAsync(teamId, user.Id, !user.IsAdmin, ct);
        if (!standing.TeamExists || (standing.Role is null && !user.IsAdmin))
        {
            throw ProblemException.NotFound(what);
        }
        if (level == TeamLevel.Lead && !user.IsAdmin && standing.Role != "lead")
        {
            throw ProblemException.Forbidden("Only a team lead or an admin can do this.");
        }
    }

    public async Task<Guid> RequireProjectAsync(Guid projectId, TeamLevel level, CancellationToken ct, string what = "Project")
    {
        var teamId = await db.Projects.Where(p => p.Id == projectId && p.HeldAt == null)
                         .Select(p => (Guid?)p.TeamId)
                         .SingleOrDefaultAsync(ct)
                     ?? throw ProblemException.NotFound(what);
        await RequireTeamAsync(teamId, level, ct, what);
        return teamId;
    }

    public async Task<Guid> RequireTaskAsync(Guid taskId, TeamLevel level, CancellationToken ct, string what = "Task")
    {
        var projectId = await db.Tasks.Where(t => t.Id == taskId)
                            .Select(t => (Guid?)t.ProjectId)
                            .SingleOrDefaultAsync(ct)
                        ?? throw ProblemException.NotFound(what);
        return await RequireProjectAsync(projectId, level, ct, what);
    }

    // A task may only be given to someone who belongs to the project's team.
    public async Task EnsureAssigneeAsync(Guid teamId, Guid? assigneeId, CancellationToken ct)
    {
        if (assigneeId is { } id && (await directory.StandingAsync(teamId, id, true, ct)).Role is null)
        {
            throw ProblemException.Unprocessable("The assignee is not a member of the project's team.");
        }
    }
}

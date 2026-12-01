using Microsoft.EntityFrameworkCore;
using TasksTeams.BuildingBlocks.Problems;
using TasksTeams.Identity.Contracts;
using TasksTeams.Teams.Contracts;

namespace TasksTeams.Tasks.Data;

// Object-level authorization for projects, tasks and comments. The team belongs to another module, so the facts
// (does it exist, what is this user's role) come from the Teams contract, and the decision from the shared rule Decide.
internal sealed class TaskAccess(TasksDbContext db, ITeamsApi teams, ICurrentUser user)
{
    public async Task RequireTeamAsync(Guid teamId, TeamLevel level, CancellationToken ct, string what = "Team")
    {
        var access = await teams.GetAccessAsync(teamId, user.Id, ct);
        switch (access.Decide(user.IsAdmin, level))
        {
            case AccessDecision.NotFound:
                throw ProblemException.NotFound(what);
            case AccessDecision.Forbidden:
                throw ProblemException.Forbidden("Only a team lead or an admin can do this.");
        }
    }

    public async Task<Guid> RequireProjectAsync(Guid projectId, TeamLevel level, CancellationToken ct)
    {
        var teamId = await db.Projects.Where(p => p.Id == projectId).Select(p => (Guid?)p.TeamId).SingleOrDefaultAsync(ct)
                     ?? throw ProblemException.NotFound("Project");
        await RequireTeamAsync(teamId, level, ct, "Project");
        return teamId;
    }

    public async Task<Guid> RequireTaskAsync(Guid taskId, TeamLevel level, CancellationToken ct)
    {
        var teamId = await db.Tasks.Where(t => t.Id == taskId).Select(t => (Guid?)t.Project!.TeamId).SingleOrDefaultAsync(ct)
                     ?? throw ProblemException.NotFound("Task");
        await RequireTeamAsync(teamId, level, ct, "Task");
        return teamId;
    }

    // A task may only be given to someone who belongs to the project's team. The platform did this in the stored function
    // reassign_task with a join; here the Teams module answers.
    public async Task EnsureAssigneeAsync(Guid teamId, Guid? assigneeId, CancellationToken ct)
    {
        if (assigneeId is { } id && (await teams.GetAccessAsync(teamId, id, ct)).Role is null)
        {
            throw ProblemException.Unprocessable("The assignee is not a member of the project's team.");
        }
    }
}

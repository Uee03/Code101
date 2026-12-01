using TasksTeams.BuildingBlocks.Problems;
using TasksTeams.Identity.Contracts;
using TasksTeams.Teams.Contracts;

namespace TasksTeams.Teams.Data;

// Object-level authorization inside the Teams module. The rule itself is TeamAccessInfo.Decide (in the contracts),
// the same one the Tasks module applies, so the two modules cannot disagree.
internal sealed class TeamGuard(ITeamsApi teams, ICurrentUser user)
{
    public async Task RequireAsync(Guid teamId, TeamLevel level, CancellationToken ct)
    {
        var access = await teams.GetAccessAsync(teamId, user.Id, ct);
        switch (access.Decide(user.IsAdmin, level))
        {
            case AccessDecision.NotFound:
                throw ProblemException.NotFound("Team");
            case AccessDecision.Forbidden:
                throw ProblemException.Forbidden("Only a team lead or an admin can do this.");
        }
    }
}

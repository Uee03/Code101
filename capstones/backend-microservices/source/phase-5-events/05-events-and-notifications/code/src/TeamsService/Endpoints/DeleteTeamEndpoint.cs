using Code101.Kit;
using Code101.TeamsService.Access;
using Code101.TeamsService.Data;
using Microsoft.EntityFrameworkCore;

namespace Code101.TeamsService.Endpoints;

// DELETE /v1/teams/{teamId} (admin).
// Chapter 2: delete at once; the database cascades to the members. Chapter 6 replaces this file with a saga,
// because by then other services hold data about the team and cannot be deleted in the same transaction.
public static class DeleteTeamEndpoint
{
    public static async Task<IResult> HandleAsync(Guid teamId, TeamsDbContext db, CurrentUser user, TeamAccess access, CancellationToken ct)
    {
        await access.RequireTeamAsync(teamId, TeamLevel.Lead, ct);
        await db.WriteAsync(user.Id, () => db.Teams.Where(t => t.Id == teamId).ExecuteDeleteAsync(ct), ct);
        return Results.NoContent();
    }
}

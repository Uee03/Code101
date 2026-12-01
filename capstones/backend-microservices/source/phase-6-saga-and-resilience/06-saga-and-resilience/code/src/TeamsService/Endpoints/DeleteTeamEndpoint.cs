using Code101.Kit;
using Code101.TeamsService.Access;
using Code101.TeamsService.Data;
using Code101.TeamsService.Messaging;
using Code101.TeamsService.Sagas;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Code101.TeamsService.Endpoints;

// DELETE /v1/teams/{teamId} (lead or admin): starts the deletion saga (chapter 6).
// Other services hold data about the team (its projects and tasks), so it cannot be deleted in one transaction any more.
// This request only does the first step in one local transaction: the team disappears for every reader (deleting_since),
// the saga row records "holding" with a deadline, and team.deletion-requested goes to the outbox. The answer is 204 as the contract
// says; the X-Saga-Id header tells the caller where to look (GET /v1/admin/sagas/{id}).
public static class DeleteTeamEndpoint
{
    public static async Task<IResult> HandleAsync(Guid teamId, HttpContext http, TeamsDbContext db, CurrentUser user, TeamAccess access,
        IOptions<SagaOptions> options, CancellationToken ct)
    {
        await access.RequireTeamAsync(teamId, TeamLevel.Lead, ct);
        var sagaId = await db.WriteAsync(user.Id, async () =>
        {
            var team = await db.Teams.SingleAsync(t => t.Id == teamId, ct);
            var now = DateTimeOffset.UtcNow;
            team.DeletingSince = now;
            var saga = new TeamDeletionSaga
            {
                Id = Guid.NewGuid(),
                TeamId = teamId,
                TeamName = team.Name,
                RequestedBy = user.Id,
                StartedAt = now,
                DeadlineAt = now.AddSeconds(options.Value.DeadlineSeconds),
            };
            db.Sagas.Add(saga);
            db.Emit("team.deletion-requested", new TeamDeletionRequested(saga.Id, teamId, user.Id));
            return saga.Id;
        }, ct);
        http.Response.Headers["X-Saga-Id"] = sagaId.ToString();
        return Results.NoContent();
    }
}

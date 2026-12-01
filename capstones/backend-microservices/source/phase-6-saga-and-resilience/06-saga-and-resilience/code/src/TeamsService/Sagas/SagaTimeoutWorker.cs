using Code101.Kit;
using Code101.TeamsService.Data;
using Code101.TeamsService.Messaging;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Code101.TeamsService.Sagas;

// The compensation. A saga that is still "holding" after its deadline is undone: the team becomes visible again, the saga is
// marked "compensated", and team.deletion-cancelled tells tasks-service to release its hold and notifications-service to tell the admin.
// Without this worker, a service that is down would leave a team invisible forever.
public sealed class SagaTimeoutWorker(IServiceScopeFactory scopes, IOptions<SagaOptions> options, ILogger<SagaTimeoutWorker> logger)
    : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await CompensateExpiredAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "The saga timeout worker failed; it will try again");
            }
            try
            {
                await Task.Delay(TimeSpan.FromSeconds(options.Value.SweepSeconds), stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }
    }

    private async Task CompensateExpiredAsync(CancellationToken ct)
    {
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<TeamsDbContext>();
        await using var transaction = await db.Database.BeginTransactionAsync(ct);

        // SKIP LOCKED: a saga that the content-held handler is finishing right now is not touched. The locks last until the commit.
        var expired = await db.Sagas
            .FromSql($"""
                      SELECT * FROM team_deletion_sagas
                      WHERE state = 'holding' AND deadline_at <= now()
                      ORDER BY deadline_at LIMIT 20 FOR UPDATE SKIP LOCKED
                      """)
            .ToListAsync(ct);
        foreach (var saga in expired)
        {
            await db.Database.ExecuteSqlAsync($"SELECT set_config('app.current_user_id', {saga.RequestedBy.ToString()}, true)", ct);
            var team = await db.Teams.SingleOrDefaultAsync(t => t.Id == saga.TeamId, ct);
            if (team is not null)
            {
                team.DeletingSince = null;
            }
            saga.State = SagaStates.Compensated;
            saga.Reason = "tasks-service did not confirm before the deadline";
            saga.FinishedAt = DateTimeOffset.UtcNow;
            db.Emit("team.deletion-cancelled",
                new TeamDeletionCancelled(saga.Id, saga.TeamId, saga.TeamName, saga.RequestedBy, saga.Reason));
            SagaTelemetry.Finished.Add(1, new KeyValuePair<string, object?>("result", SagaStates.Compensated));
            logger.LogWarning("Saga {SagaId} for team {TeamId} timed out and was compensated", saga.Id, saga.TeamId);
        }
        if (expired.Count > 0)
        {
            await db.SaveChangesAsync(ct);
        }
        await transaction.CommitAsync(ct);
    }
}

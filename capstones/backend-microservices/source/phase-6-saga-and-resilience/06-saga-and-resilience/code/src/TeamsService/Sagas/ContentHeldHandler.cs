using System.Text.Json;
using Code101.Kit;
using Code101.TeamsService.Data;
using Code101.TeamsService.Messaging;
using Microsoft.EntityFrameworkCore;

namespace Code101.TeamsService.Sagas;

// What teams-service reads from tasks-service: its OWN record, only the fields it needs.
public sealed record ContentHeldEvent(Guid SagaId, Guid TeamId, int ProjectCount, int TaskCount);

// The pivot of the saga. "tasks-service holds the team's content" means every step that could still fail is done, so the team
// can be deleted for good. From here on nothing is compensated any more: the remaining steps (purge, notify) only move forward.
public sealed class ContentHeldHandler(ILogger<ContentHeldHandler> logger) : IMessageHandler<TeamsDbContext>
{
    public IReadOnlyCollection<string> Types { get; } = ["team.content-held"];

    public async Task HandleAsync(TeamsDbContext db, Incoming message, CancellationToken ct)
    {
        var held = JsonSerializer.Deserialize<ContentHeldEvent>(message.Payload, JsonSerializerOptions.Web)
                   ?? throw new InvalidOperationException("The team.content-held message has no body.");

        // FOR UPDATE: the timeout worker locks the same row. Whoever gets the lock first decides; the other one then sees a finished saga.
        var saga = (await db.Sagas
            .FromSql($"SELECT * FROM team_deletion_sagas WHERE id = {held.SagaId} FOR UPDATE")
            .ToListAsync(ct)).FirstOrDefault();
        if (saga is null || saga.State != SagaStates.Holding)
        {
            logger.LogWarning("Ignoring a late team.content-held for saga {SagaId}: the saga is {State}", held.SagaId, saga?.State ?? "unknown");
            return;
        }

        var memberIds = await db.TeamMembers.Where(m => m.TeamId == saga.TeamId).Select(m => m.UserId).ToListAsync(ct);
        // The audit trigger records who asked for the deletion. The database cascades the delete to team_members.
        await db.Database.ExecuteSqlAsync($"SELECT set_config('app.current_user_id', {saga.RequestedBy.ToString()}, true)", ct);
        await db.Teams.Where(t => t.Id == saga.TeamId).ExecuteDeleteAsync(ct);

        saga.State = SagaStates.Completed;
        saga.ProjectCount = held.ProjectCount;
        saga.TaskCount = held.TaskCount;
        saga.FinishedAt = DateTimeOffset.UtcNow;
        db.Emit("team.deleted", new TeamDeleted(saga.Id, saga.TeamId, saga.TeamName, saga.RequestedBy, memberIds));
        SagaTelemetry.Finished.Add(1, new KeyValuePair<string, object?>("result", SagaStates.Completed));
    }
}

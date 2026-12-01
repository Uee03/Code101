using System.Text.Json;
using Code101.Kit;
using Code101.TasksService.Data;
using Microsoft.EntityFrameworkCore;

namespace Code101.TasksService.Messaging;

// What tasks-service reads from the three team-deletion events (tasks-service's OWN records, only the fields it needs).
public sealed record DeletionRequestedEvent(Guid SagaId, Guid TeamId);

public sealed record TeamDeletedEvent(Guid SagaId, Guid TeamId, Guid RequestedBy);

public sealed record DeletionCancelledEvent(Guid SagaId, Guid TeamId);

// tasks-service's part of the team deletion saga:
//   team.deletion-requested -> hold the team's projects (they vanish from every read) and answer team.content-held
//   team.deleted            -> the point of no return has passed: purge the projects and forget the team
//   team.deletion-cancelled -> compensation: release the hold, nothing was lost
// Every statement is safe to run twice, and the consumer host's inbox stops a duplicate message before it gets here.
public sealed class TeamDeletionHandlers : IMessageHandler<TasksDbContext>
{
    public IReadOnlyCollection<string> Types { get; } = ["team.deletion-requested", "team.deleted", "team.deletion-cancelled"];

    public async Task HandleAsync(TasksDbContext db, Incoming message, CancellationToken ct)
    {
        switch (message.Type)
        {
            case "team.deletion-requested":
                var requested = Read<DeletionRequestedEvent>(message);
                var projects = await db.Projects.CountAsync(p => p.TeamId == requested.TeamId, ct);
                var tasks = await db.Tasks.CountAsync(t => db.Projects.Any(p => p.Id == t.ProjectId && p.TeamId == requested.TeamId), ct);
                await db.Database.ExecuteSqlAsync(
                    $"UPDATE projects SET held_at = now() WHERE team_id = {requested.TeamId} AND held_at IS NULL", ct);
                db.Emit("team.content-held", new TeamContentHeld(requested.SagaId, requested.TeamId, projects, tasks));
                break;
            case "team.deleted":
                var deleted = Read<TeamDeletedEvent>(message);
                // The audit trigger records who asked for the deletion, not "nobody".
                await db.Database.ExecuteSqlAsync($"SELECT set_config('app.current_user_id', {deleted.RequestedBy.ToString()}, true)", ct);
                await db.Database.ExecuteSqlAsync($"DELETE FROM projects WHERE team_id = {deleted.TeamId}", ct);
                await db.Database.ExecuteSqlAsync($"DELETE FROM member_refs WHERE team_id = {deleted.TeamId}", ct);
                await db.Database.ExecuteSqlAsync($"DELETE FROM team_refs WHERE team_id = {deleted.TeamId}", ct);
                break;
            case "team.deletion-cancelled":
                var cancelled = Read<DeletionCancelledEvent>(message);
                await db.Database.ExecuteSqlAsync(
                    $"UPDATE projects SET held_at = NULL WHERE team_id = {cancelled.TeamId} AND held_at IS NOT NULL", ct);
                break;
        }
    }

    private static T Read<T>(Incoming message) =>
        JsonSerializer.Deserialize<T>(message.Payload, JsonSerializerOptions.Web)
        ?? throw new InvalidOperationException($"The {message.Type} message has no body.");
}
